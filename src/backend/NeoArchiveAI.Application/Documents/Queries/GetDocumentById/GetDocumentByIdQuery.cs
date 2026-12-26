using NeoArchiveAI.Application.Documents;

namespace NeoArchiveAI.Application.Documents.Queries.GetDocumentById;

public sealed record GetDocumentByIdQuery(Guid Id, DocumentActor Actor);
