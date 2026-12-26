using NeoArchiveAI.Application.Documents;

namespace NeoArchiveAI.Application.OCR.Commands.ExtractText;

public sealed record ExtractTextCommand(
    Guid DocumentId,
    DocumentActor Actor);
