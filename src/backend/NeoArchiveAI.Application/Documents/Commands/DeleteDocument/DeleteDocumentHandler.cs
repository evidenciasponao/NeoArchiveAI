using NeoArchiveAI.Application.Abstractions.Persistence;
using NeoArchiveAI.Application.Exceptions;

namespace NeoArchiveAI.Application.Documents.Commands.DeleteDocument;

public class DeleteDocumentHandler
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly DeleteDocumentValidator _validator;

    public DeleteDocumentHandler(
        IDocumentRepository documentRepository,
        IUnitOfWork unitOfWork,
        DeleteDocumentValidator validator)
    {
        _documentRepository = documentRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<bool> Handle(
        DeleteDocumentCommand command,
        CancellationToken cancellationToken = default)
    {
        var validation = await _validator.ValidateAsync(command, cancellationToken);
        if (!validation.IsValid)
        {
            var errors = validation.Errors
                .GroupBy(error => error.PropertyName)
                .ToDictionary(
                    group => group.Key,
                    group => group.Select(error => error.ErrorMessage).ToArray());

            throw new ValidationException(errors);
        }

        // Buscar documento
        var document = await _documentRepository.GetByIdAsync(
            command.Id,
            command.Actor.UserId,
            command.Actor.IsAdmin);

        if (document is null)
        {
            return false;
        }

        // Eliminación lógica
        document.Delete();

        // Marcar entidad como modificada
        await _documentRepository.UpdateAsync(document);

        // Guardar cambios
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
