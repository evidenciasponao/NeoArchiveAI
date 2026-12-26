namespace NeoArchiveAI.Application.Documents.Commands.CreateDocument;

public sealed class DocumentUploadOptions
{
    public const long DefaultMaxFileSizeBytes = 25L * 1024 * 1024;

    public long MaxFileSizeBytes { get; }

    public DocumentUploadOptions(long maxFileSizeBytes = DefaultMaxFileSizeBytes)
    {
        if (maxFileSizeBytes <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(maxFileSizeBytes),
                "The maximum document file size must be greater than zero.");
        }

        MaxFileSizeBytes = maxFileSizeBytes;
    }
}
