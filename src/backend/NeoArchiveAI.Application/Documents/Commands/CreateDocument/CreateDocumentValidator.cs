using FluentValidation;

namespace NeoArchiveAI.Application.Documents.Commands.CreateDocument;

public class CreateDocumentValidator : AbstractValidator<CreateDocumentCommand>
{
    private static readonly IReadOnlyDictionary<string, string[]> AllowedMimeTypes =
        new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase)
        {
            [".png"] = ["image/png"],
            [".jpg"] = ["image/jpeg"],
            [".jpeg"] = ["image/jpeg"],
            [".bmp"] = ["image/bmp", "image/x-ms-bmp"],
            [".tif"] = ["image/tiff"],
            [".tiff"] = ["image/tiff"],
            [".pdf"] = ["application/pdf"]
        };

    private readonly long _maxFileSizeBytes;

    public CreateDocumentValidator()
        : this(new DocumentUploadOptions())
    {
    }

    public CreateDocumentValidator(DocumentUploadOptions options)
    {
        _maxFileSizeBytes = options.MaxFileSizeBytes;

        RuleFor(x => x.Title)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(x => x.Description)
            .MaximumLength(1000);

        RuleFor(x => x.FileName)
            .NotEmpty();

        RuleFor(x => x.FileName)
            .Must(HasAllowedExtension)
            .WithMessage("The file extension is not allowed.");

        RuleFor(x => x)
            .Must(HasCompatibleMimeType)
            .WithMessage("The file MIME type does not match its extension.");

        RuleFor(x => x.FileStream)
            .Must(HasContent)
            .WithMessage("The uploaded file must not be empty.");

        RuleFor(x => x.FileStream)
            .Must(IsWithinSizeLimit)
            .WithMessage($"The uploaded file exceeds the maximum size of {_maxFileSizeBytes} bytes.");

        RuleFor(x => x)
            .MustAsync(HasValidContentSignatureAsync)
            .WithMessage("The file content does not match its extension.");

        RuleFor(x => x.CategoryId)
            .NotEmpty();

        RuleFor(x => x.Actor.UserId)
            .NotEmpty();
    }

    private static bool HasAllowedExtension(string fileName)
    {
        var extension = Path.GetExtension(fileName ?? string.Empty);
        return AllowedMimeTypes.ContainsKey(extension);
    }

    private static bool HasCompatibleMimeType(CreateDocumentCommand command)
    {
        var extension = Path.GetExtension(command.FileName ?? string.Empty);
        if (!AllowedMimeTypes.TryGetValue(extension, out var mimeTypes))
        {
            return false;
        }

        var mimeType = command.MimeType?.Split(';', 2)[0].Trim();
        return string.IsNullOrEmpty(mimeType) ||
               string.Equals(mimeType, "application/octet-stream", StringComparison.OrdinalIgnoreCase) ||
               mimeTypes.Contains(mimeType, StringComparer.OrdinalIgnoreCase);
    }

    private static bool HasContent(Stream stream) =>
        stream.CanSeek && stream.Length > 0;

    private bool IsWithinSizeLimit(Stream stream) =>
        stream.CanSeek && stream.Length <= _maxFileSizeBytes;

    private static async Task<bool> HasValidContentSignatureAsync(
        CreateDocumentCommand command,
        CancellationToken cancellationToken)
    {
        var stream = command.FileStream;
        if (!stream.CanRead || !stream.CanSeek || stream.Length == 0)
        {
            return false;
        }

        var originalPosition = stream.Position;
        try
        {
            stream.Position = 0;
            var header = new byte[(int)Math.Min(stream.Length, 1024)];
            var headerLength = await ReadAtMostAsync(stream, header, cancellationToken);
            var extension = Path.GetExtension(command.FileName ?? string.Empty);

            return extension.ToLowerInvariant() switch
            {
                ".png" => await IsPngAsync(stream, header, headerLength, cancellationToken),
                ".jpg" or ".jpeg" => await IsJpegAsync(stream, header, headerLength, cancellationToken),
                ".bmp" => IsBmp(header, headerLength, stream.Length),
                ".tif" or ".tiff" => IsTiff(header, headerLength, stream.Length),
                ".pdf" => await IsPdfAsync(stream, header, headerLength, cancellationToken),
                _ => false
            };
        }
        catch (IOException)
        {
            return false;
        }
        finally
        {
            stream.Position = originalPosition;
        }
    }

    private static async Task<bool> IsPngAsync(
        Stream stream,
        byte[] header,
        int headerLength,
        CancellationToken cancellationToken)
    {
        ReadOnlySpan<byte> signature = [137, 80, 78, 71, 13, 10, 26, 10];
        if (headerLength < 24 || !header.AsSpan(0, 8).SequenceEqual(signature) ||
            !header.AsSpan(8, 4).SequenceEqual("\0\0\0\r"u8) ||
            !header.AsSpan(12, 4).SequenceEqual("IHDR"u8))
        {
            return false;
        }

        var tail = await ReadTailAsync(stream, 12, cancellationToken);
        return tail.Length == 12 &&
               tail.AsSpan(0, 4).SequenceEqual("\0\0\0\0"u8) &&
               tail.AsSpan(4, 4).SequenceEqual("IEND"u8);
    }

    private static async Task<bool> IsJpegAsync(
        Stream stream,
        byte[] header,
        int headerLength,
        CancellationToken cancellationToken)
    {
        if (headerLength < 3 || header[0] != 0xFF || header[1] != 0xD8 || header[2] != 0xFF)
        {
            return false;
        }

        var tail = await ReadTailAsync(stream, 1024, cancellationToken);
        return ContainsMarker(tail, [0xFF, 0xD9]);
    }

    private static bool IsBmp(byte[] header, int length, long fileLength) =>
        length >= 26 && header[0] == (byte)'B' && header[1] == (byte)'M' &&
        BitConverter.ToUInt32(header, 14) is 12 or 40 or 52 or 56 or 108 or 124 &&
        BitConverter.ToUInt32(header, 10) >= 26 &&
        BitConverter.ToUInt32(header, 10) <= fileLength;

    private static bool IsTiff(byte[] header, int length, long fileLength)
    {
        if (length < 8)
        {
            return false;
        }

        var littleEndian = header[0] == (byte)'I' && header[1] == (byte)'I';
        var bigEndian = header[0] == (byte)'M' && header[1] == (byte)'M';
        if (!littleEndian && !bigEndian)
        {
            return false;
        }

        var magic = littleEndian
            ? BitConverter.ToUInt16(header, 2)
            : (ushort)((header[2] << 8) | header[3]);

        if (magic == 42)
        {
            var ifdOffset = littleEndian
                ? BitConverter.ToUInt32(header, 4)
                : (uint)((header[4] << 24) | (header[5] << 16) | (header[6] << 8) | header[7]);
            return ifdOffset >= 8 && (ulong)ifdOffset + 6 <= (ulong)fileLength;
        }

        if (magic == 43 && length >= 16 && header[4] == 8 && header[5] == 0)
        {
            var ifdOffset = littleEndian
                ? BitConverter.ToUInt64(header, 8)
                : ReadUInt64BigEndian(header, 8);
            return ifdOffset >= 16 && ifdOffset <= (ulong)fileLength - 16;
        }

        return false;
    }

    private static async Task<bool> IsPdfAsync(
        Stream stream,
        byte[] header,
        int headerLength,
        CancellationToken cancellationToken)
    {
        if (!ContainsMarker(header.AsSpan(0, headerLength), "%PDF-"u8))
        {
            return false;
        }

        var tail = await ReadTailAsync(stream, 1024, cancellationToken);
        return ContainsMarker(tail, "%%EOF"u8);
    }

    private static async Task<byte[]> ReadTailAsync(
        Stream stream,
        int maxBytes,
        CancellationToken cancellationToken)
    {
        var length = (int)Math.Min(stream.Length, maxBytes);
        var tail = new byte[length];
        stream.Position = stream.Length - length;
        var read = await ReadAtMostAsync(stream, tail, cancellationToken);
        return read == length ? tail : tail[..read];
    }

    private static async Task<int> ReadAtMostAsync(
        Stream stream,
        Memory<byte> buffer,
        CancellationToken cancellationToken)
    {
        var totalRead = 0;
        while (totalRead < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer[totalRead..], cancellationToken);
            if (read == 0)
            {
                break;
            }

            totalRead += read;
        }

        return totalRead;
    }

    private static bool ContainsMarker(ReadOnlySpan<byte> content, ReadOnlySpan<byte> marker)
    {
        return content.IndexOf(marker) >= 0;
    }

    private static ulong ReadUInt64BigEndian(byte[] bytes, int offset)
    {
        ulong value = 0;
        for (var index = 0; index < 8; index++)
        {
            value = (value << 8) | bytes[offset + index];
        }

        return value;
    }
}
