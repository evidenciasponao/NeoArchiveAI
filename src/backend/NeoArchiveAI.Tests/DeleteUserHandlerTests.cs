using NeoArchiveAI.Application.Abstractions.Persistence;
using NeoArchiveAI.Application.Exceptions;
using NeoArchiveAI.Application.Users.Commands.DeleteUser;
using NeoArchiveAI.Domain.Entities;
using NeoArchiveAI.Domain.Enums;

namespace NeoArchiveAI.Tests;

public sealed class DeleteUserHandlerTests
{
    [Fact]
    public async Task Delete_rejects_actor_deleting_own_admin_account()
    {
        var actor = CreateAdmin();
        var repository = new TestUserRepository(actor);
        var unitOfWork = new TestUnitOfWork();
        var handler = new DeleteUserHandler(repository, unitOfWork);

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new DeleteUserCommand(actor.Id, actor.Id),
            CancellationToken.None));

        Assert.NotEqual(EntityStatus.Deleted, actor.Status);
        Assert.Equal(0, unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Delete_allows_admin_to_delete_another_ordinary_user()
    {
        var actor = CreateAdmin();
        var target = CreateUser();
        var repository = new TestUserRepository(actor, target);
        var unitOfWork = new TestUnitOfWork();
        var handler = new DeleteUserHandler(repository, unitOfWork);

        await handler.Handle(
            new DeleteUserCommand(target.Id, actor.Id),
            CancellationToken.None);

        Assert.Equal(EntityStatus.Deleted, target.Status);
        Assert.Equal(1, await repository.CountActiveAdministratorsAsync());
        Assert.Equal(1, unitOfWork.SaveChangesCalls);
        Assert.Equal(1, unitOfWork.SerializableTransactions);
    }

    [Fact]
    public async Task Delete_allows_deleting_another_admin_when_a_second_admin_remains()
    {
        var actor = CreateAdmin();
        var target = CreateAdmin();
        var repository = new TestUserRepository(actor, target);
        var unitOfWork = new TestUnitOfWork();
        var handler = new DeleteUserHandler(repository, unitOfWork);

        await handler.Handle(
            new DeleteUserCommand(target.Id, actor.Id),
            CancellationToken.None);

        Assert.Equal(EntityStatus.Deleted, target.Status);
        Assert.Equal(1, await repository.CountActiveAdministratorsAsync());
        Assert.Equal(1, unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task Delete_rejects_deleting_the_last_active_admin()
    {
        var target = CreateAdmin();
        var repository = new TestUserRepository(target);
        var unitOfWork = new TestUnitOfWork();
        var handler = new DeleteUserHandler(repository, unitOfWork);

        await Assert.ThrowsAsync<ConflictException>(() => handler.Handle(
            new DeleteUserCommand(target.Id, Guid.NewGuid()),
            CancellationToken.None));

        Assert.NotEqual(EntityStatus.Deleted, target.Status);
        Assert.Equal(0, unitOfWork.SaveChangesCalls);
        Assert.Equal(1, unitOfWork.SerializableTransactions);
    }

    private static User CreateUser()
    {
        return new User("First", "Last", $"{Guid.NewGuid():N}@example.com", "hash");
    }

    private static User CreateAdmin()
    {
        var user = CreateUser();
        user.PromoteToAdmin();
        return user;
    }

    private sealed class TestUserRepository : IUserRepository
    {
        private readonly List<User> _users;

        public TestUserRepository(params User[] users)
        {
            _users = users.ToList();
        }

        public Task<User?> GetByIdAsync(Guid id)
        {
            return Task.FromResult(_users.FirstOrDefault(user =>
                user.Id == id && user.Status != EntityStatus.Deleted));
        }

        public Task<User?> GetByEmailAsync(string email)
        {
            return Task.FromResult(_users.FirstOrDefault(user =>
                user.Email == email && user.Status != EntityStatus.Deleted));
        }

        public Task<IReadOnlyList<User>> GetAllAsync()
        {
            return Task.FromResult<IReadOnlyList<User>>(_users
                .Where(user => user.Status != EntityStatus.Deleted)
                .ToList());
        }

        public Task<int> CountActiveAdministratorsAsync(
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(_users.Count(user =>
                user.Role == UserRole.Admin &&
                user.Status != EntityStatus.Deleted));
        }

        public Task AddAsync(User user)
        {
            _users.Add(user);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(User user) => Task.CompletedTask;

        public Task DeleteAsync(User user)
        {
            _users.Remove(user);
            return Task.CompletedTask;
        }
    }

    private sealed class TestUnitOfWork : IUnitOfWork
    {
        public int SaveChangesCalls { get; private set; }

        public int SerializableTransactions { get; private set; }

        public Task<int> SaveChangesAsync(
            CancellationToken cancellationToken = default)
        {
            SaveChangesCalls++;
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
}
