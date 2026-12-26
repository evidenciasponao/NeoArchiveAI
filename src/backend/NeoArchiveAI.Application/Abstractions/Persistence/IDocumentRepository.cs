using NeoArchiveAI.Domain.Entities;

namespace NeoArchiveAI.Application.Abstractions.Persistence;

public interface IDocumentRepository
{
    Task<Document?> GetByIdAsync(Guid id, Guid userId, bool isAdmin);

    Task<IReadOnlyList<Document>> GetAllAsync(Guid userId, bool isAdmin);

    Task AddAsync(Document document);

    Task UpdateAsync(Document document);

    Task DeleteAsync(Document document);
}
