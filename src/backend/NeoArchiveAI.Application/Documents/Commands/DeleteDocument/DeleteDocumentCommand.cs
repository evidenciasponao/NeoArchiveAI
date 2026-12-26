using NeoArchiveAI.Application.Documents;

namespace NeoArchiveAI.Application.Documents.Commands.DeleteDocument;

public sealed record DeleteDocumentCommand(
    Guid Id,
    DocumentActor Actor);
