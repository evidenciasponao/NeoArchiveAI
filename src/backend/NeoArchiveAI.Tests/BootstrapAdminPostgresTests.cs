using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NeoArchiveAI.Application.Abstractions.Hashing;
using NeoArchiveAI.Application.Abstractions.Persistence;
using NeoArchiveAI.Application.Exceptions;
using NeoArchiveAI.Application.Users.Commands.BootstrapAdmin;
using NeoArchiveAI.Application.Users.Commands.CreateUser;
using NeoArchiveAI.Application.Users.Commands.PromoteUserToAdmin;
using NeoArchiveAI.Domain.Entities;
using NeoArchiveAI.Domain.Enums;
using NeoArchiveAI.Infrastructure.Persistence.Contexts;

namespace NeoArchiveAI.Tests;

public sealed class BootstrapAdminPostgresTests : IClassFixture<AuthorizationApiFixture>
{
    private readonly AuthorizationApiFixture _fixture;

    public BootstrapAdminPostgresTests(AuthorizationApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Bootstrap_creates_admin_with_BCrypt_password_and_rejects_second_call()
    {
        await PrepareEmptyUsersAsync();

        await using (var scope = _fixture.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<BootstrapAdminHandler>()
                .Handle(ValidCommand, CancellationToken.None);
        }

        await using (var scope = _fixture.CreateScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
            var admin = await database.Users.SingleAsync();

            Assert.Equal(UserRole.Admin, admin.Role);
            Assert.NotEqual(ValidCommand.Password, admin.PasswordHash);
            Assert.True(hasher.Verify(ValidCommand.Password, admin.PasswordHash));

            await Assert.ThrowsAsync<ConflictException>(() =>
                scope.ServiceProvider.GetRequiredService<BootstrapAdminHandler>()
                    .Handle(ValidCommand with { Email = "second@example.test" }, CancellationToken.None));
        }
    }

    [Fact]
    public async Task Concurrent_bootstrap_attempts_leave_exactly_one_active_admin()
    {
        await PrepareEmptyUsersAsync();

        var outcomes = await Task.WhenAll(
            TryBootstrapAsync(ValidCommand with { Email = "first@example.test" }),
            TryBootstrapAsync(ValidCommand with { Email = "second@example.test" }));

        Assert.Single(outcomes, created => created);

        await using var scope = _fixture.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        Assert.Equal(1, await database.Users.CountAsync(user =>
            user.Role == UserRole.Admin && user.Status == EntityStatus.Active));
    }

    [Fact]
    public async Task Active_admin_unique_index_is_enforced_for_other_writers()
    {
        await PrepareEmptyUsersAsync();
        await TryBootstrapAsync(ValidCommand);

        await using var scope = _fixture.CreateScope();
        var services = scope.ServiceProvider;
        var unitOfWork = services.GetRequiredService<IUnitOfWork>();
        var repository = services.GetRequiredService<IUserRepository>();

        await Assert.ThrowsAsync<ConflictException>(() =>
            unitOfWork.ExecuteInSerializableTransactionAsync(async cancellationToken =>
            {
                await repository.AddAsync(User.CreateAdministrator(
                    "Second", "Admin", "second@example.test", "hash"));
                await unitOfWork.SaveChangesAsync(cancellationToken);
                return true;
            }));
    }

    [Fact]
    public async Task Bootstrap_admin_coexists_with_existing_promote_admin_command()
    {
        await PrepareEmptyUsersAsync();
        await TryBootstrapAsync(ValidCommand);

        await using var scope = _fixture.CreateScope();
        var services = scope.ServiceProvider;
        var createUser = services.GetRequiredService<CreateUserHandler>();
        var ordinaryUser = await createUser.Handle(
            new CreateUserCommand(
                "Regular", "User", "regular@example.test", "RegularPassword1"),
            CancellationToken.None);

        var promote = services.GetRequiredService<PromoteUserToAdminHandler>();
        await Assert.ThrowsAsync<ConflictException>(() => promote.Handle(
            new PromoteUserToAdminCommand(ordinaryUser.Email),
            CancellationToken.None));

        var alreadyAdmin = await promote.Handle(
            new PromoteUserToAdminCommand(ValidCommand.Email),
            CancellationToken.None);
        Assert.Equal(PromoteUserToAdminResult.AlreadyAdmin, alreadyAdmin);
    }

    private async Task<bool> TryBootstrapAsync(BootstrapAdminCommand command)
    {
        await using var scope = _fixture.CreateScope();
        try
        {
            await scope.ServiceProvider.GetRequiredService<BootstrapAdminHandler>()
                .Handle(command, CancellationToken.None);
            return true;
        }
        catch (ConflictException)
        {
            return false;
        }
    }

    private async Task PrepareEmptyUsersAsync()
    {
        await _fixture.ResetDatabaseAsync();
        await using var scope = _fixture.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        database.Documents.RemoveRange(await database.Documents.ToListAsync());
        database.Users.RemoveRange(await database.Users.ToListAsync());
        await database.SaveChangesAsync();
    }

    private static BootstrapAdminCommand ValidCommand => new(
        "Initial",
        "Administrator",
        "initial-admin@example.test",
        "StrongAdminPassword1");
}
