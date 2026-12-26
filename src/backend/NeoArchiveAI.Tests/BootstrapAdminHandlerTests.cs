using NeoArchiveAI.Application.Abstractions.Hashing;
using NeoArchiveAI.Application.Abstractions.Persistence;
using NeoArchiveAI.Application.Exceptions;
using NeoArchiveAI.Application.Users.Commands.BootstrapAdmin;
using NeoArchiveAI.Application.Users.Commands.CreateUser;
using NeoArchiveAI.Domain.Entities;
using NeoArchiveAI.Domain.Enums;

namespace NeoArchiveAI.Tests;

public sealed class BootstrapAdminHandlerTests
{
    [Fact]
    public async Task Creates_first_user_as_admin_inside_serializable_transaction()
    {
        var repository = new FakeUserRepository();
        var unitOfWork = new FakeUnitOfWork();
        var hasher = new FakePasswordHasher();
        var handler = CreateHandler(repository, unitOfWork, hasher);

        await handler.Handle(ValidCommand, CancellationToken.None);

        var administrator = Assert.Single(repository.Users);
        Assert.Equal(UserRole.Admin, administrator.Role);
        Assert.Equal("test-bcrypt-hash", administrator.PasswordHash);
        Assert.Equal(1, unitOfWork.SerializableTransactions);
        Assert.Equal(1, unitOfWork.Saves);
        Assert.Equal(1, hasher.HashCalls);
    }

    [Fact]
    public async Task Rejects_bootstrap_when_an_active_admin_exists()
    {
        var repository = new FakeUserRepository();
        var admin = User.CreateAdministrator(
            "Existing", "Admin", "existing@example.test", "hash");
        await repository.AddAsync(admin);
        var unitOfWork = new FakeUnitOfWork();
        var handler = CreateHandler(repository, unitOfWork, new FakePasswordHasher());

        await Assert.ThrowsAsync<ConflictException>(() =>
            handler.Handle(ValidCommand, CancellationToken.None));

        Assert.Single(repository.Users);
        Assert.Equal(0, unitOfWork.Saves);
    }

    [Fact]
    public async Task Rejects_invalid_credentials_before_hashing_or_database_work()
    {
        var repository = new FakeUserRepository();
        var unitOfWork = new FakeUnitOfWork();
        var hasher = new FakePasswordHasher();
        var handler = CreateHandler(repository, unitOfWork, hasher);

        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(
                ValidCommand with { Password = "weak" },
                CancellationToken.None));

        Assert.Empty(repository.Users);
        Assert.Equal(0, unitOfWork.SerializableTransactions);
        Assert.Equal(0, hasher.HashCalls);
    }

    private static BootstrapAdminHandler CreateHandler(
        FakeUserRepository repository,
        FakeUnitOfWork unitOfWork,
        FakePasswordHasher hasher) =>
        new(repository, hasher, unitOfWork, new CreateUserValidator());

    private static BootstrapAdminCommand ValidCommand => new(
        "First",
        "Last",
        "first.last@example.test",
        "StrongPassword1");

    private sealed class FakeUserRepository : IUserRepository
    {
        public List<User> Users { get; } = [];

        public Task<User?> GetByIdAsync(Guid id) =>
            Task.FromResult(Users.FirstOrDefault(user => user.Id == id));

        public Task<User?> GetByEmailAsync(string email) =>
            Task.FromResult(Users.FirstOrDefault(user => user.Email == email));

        public Task<IReadOnlyList<User>> GetAllAsync() =>
            Task.FromResult<IReadOnlyList<User>>(Users);

        public Task<int> CountActiveAdministratorsAsync(
            CancellationToken cancellationToken = default) =>
            Task.FromResult(Users.Count(user =>
                user.Role == UserRole.Admin && user.Status != EntityStatus.Deleted));

        public Task AddAsync(User user)
        {
            Users.Add(user);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(User user) => Task.CompletedTask;

        public Task DeleteAsync(User user)
        {
            Users.Remove(user);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public int SerializableTransactions { get; private set; }
        public int Saves { get; private set; }

        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
        {
            Saves++;
            return Task.FromResult(1);
        }

        public async Task<TResult> ExecuteInSerializableTransactionAsync<TResult>(
            Func<CancellationToken, Task<TResult>> operation,
            CancellationToken cancellationToken = default)
        {
            SerializableTransactions++;
            return await operation(cancellationToken);
        }
    }

    private sealed class FakePasswordHasher : IPasswordHasher
    {
        public int HashCalls { get; private set; }

        public string Hash(string password)
        {
            HashCalls++;
            return "test-bcrypt-hash";
        }

        public bool Verify(string password, string passwordHash) =>
            password == "StrongPassword1" && passwordHash == "test-bcrypt-hash";
    }
}
