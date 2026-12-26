using NeoArchiveAI.Application.Documents;

namespace NeoArchiveAI.Application.Documents.Queries.DownloadDocument;

public sealed record DownloadDocumentQuery(Guid Id, DocumentActor Actor);
