using NeoArchiveAI.Application.Abstractions.Hashing;
using NeoArchiveAI.Application.Abstractions.Persistence;
using NeoArchiveAI.Application.Abstractions.Storage;
using NeoArchiveAI.Application.Exceptions;
using NeoArchiveAI.Domain.Entities;

namespace NeoArchiveAI.Application.Documents.Commands.CreateDocument;

public class CreateDocumentHandler
{
    private readonly IDocumentRepository _documentRepository;
    private readonly IFileStorageService _fileStorageService;
    private readonly IHashService _hashService;
    private readonly IUnitOfWork _unitOfWork;
    private readonly CreateDocumentValidator _validator;

    public CreateDocumentHandler(
        IDocumentRepository documentRepository,
        IFileStorageService fileStorageService,
        IHashService hashService,
        IUnitOfWork unitOfWork,
        CreateDocumentValidator validator)
    {
        _documentRepository = documentRepository;
        _fileStorageService = fileStorageService;
        _hashService = hashService;
        _unitOfWork = unitOfWork;
        _validator = validator;
    }

    public async Task<CreateDocumentResponse> Handle(
        CreateDocumentCommand command,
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

        // Reiniciar Stream
        command.FileStream.Position = 0;

        // Extensión
        var extension = Path.GetExtension(command.FileName)
            .ToLowerInvariant();

        // Tamaño
        var size = command.FileStream.Length;

        // Hash
        var hash = await _hashService.ComputeHashAsync(
            command.FileStream,
            cancellationToken);

        // Reiniciar Stream
        command.FileStream.Position = 0;

        // Guardar archivo
        var storagePath = await _fileStorageService.SaveAsync(
            command.FileStream,
            command.FileName,
            cancellationToken);

        // Crear entidad
        var document = new Document(
            command.Title,
            command.Description,
            command.FileName,
            extension,
            command.MimeType,
            size,
            storagePath,
            hash,
            command.CategoryId,
            command.Actor.UserId);

        // Agregar al DbContext
        await _documentRepository.AddAsync(document);

        // Guardar definitivamente en PostgreSQL
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return new CreateDocumentResponse(
            document.Id,
            document.Title,
            document.FileName,
            document.StoragePath);
    }
}
