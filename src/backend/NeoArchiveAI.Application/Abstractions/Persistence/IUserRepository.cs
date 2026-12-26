using NeoArchiveAI.Domain.Entities;

namespace NeoArchiveAI.Application.Abstractions.Persistence;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id);

    Task<User?> GetByEmailAsync(string email);

    Task<IReadOnlyList<User>> GetAllAsync();

    Task<int> CountActiveAdministratorsAsync(
        CancellationToken cancellationToken = default);

    Task AddAsync(User user);

    Task UpdateAsync(User user);

    Task DeleteAsync(User user);
}
