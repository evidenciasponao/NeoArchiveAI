using NeoArchiveAI.Application.Abstractions.Persistence;
using NeoArchiveAI.Application.Exceptions;

namespace NeoArchiveAI.Application.Documents.Commands.UpdateDocument;

public class UpdateDocumentHandler
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly UpdateDocumentValidator _validator;

    public UpdateDocumentHandler(
        IDocumentRepository documentRepository,
        IUnitOfWork unitOfWork,
        UpdateDocumentValidator validator)
    {
        _documentRepository = documentRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<bool> Handle(
        UpdateDocumentCommand command,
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

        var document = await _documentRepository.GetByIdAsync(
            command.Id,
            command.Actor.UserId,
            command.Actor.IsAdmin);

        if (document is null)
        {
            return false;
        }

        document.UpdateInformation(
            command.Title,
            command.Description,
            command.CategoryId);

        await _documentRepository.UpdateAsync(document);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
