using NeoArchiveAI.Application.Documents;

namespace NeoArchiveAI.Application.AI.Commands.AnalyzeDocument;

public sealed record AnalyzeDocumentCommand(
    Guid DocumentId,
    DocumentActor Actor);
