using NeoArchiveAI.Application.Abstractions.Storage;
using Microsoft.Extensions.Configuration;

namespace NeoArchiveAI.Infrastructure.Storage;

public class LocalFileStorageService : IFileStorageService
{
    private readonly string _storageRoot;

    public LocalFileStorageService(IConfiguration configuration)
    {
        var configuredPath = configuration["Storage:UploadPath"];
        _storageRoot = Path.GetFullPath(
            string.IsNullOrWhiteSpace(configuredPath) ? "Storage" : configuredPath);
    }

    public async Task<string> SaveAsync(
        Stream stream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        var today = DateTime.UtcNow;

        var relativeFolder = Path.Combine(
            today.Year.ToString(),
            today.Month.ToString("00"),
            today.Day.ToString("00"));

        var uploadsFolder = Path.Combine(_storageRoot, relativeFolder);

        Directory.CreateDirectory(uploadsFolder);

        var extension = Path.GetExtension(fileName);

        var storedFileName = $"{Guid.NewGuid()}{extension}";

        var fullPath = Path.Combine(
            uploadsFolder,
            storedFileName);

        await using var fileStream = new FileStream(
            fullPath,
            FileMode.Create,
            FileAccess.Write,
            FileShare.None);

        await stream.CopyToAsync(fileStream, cancellationToken);

        return Path.Combine(relativeFolder, storedFileName)
            .Replace("\\", "/");
    }

    public Task<Stream> OpenReadAsync(
        string storagePath,
        CancellationToken cancellationToken = default)
    {
        var fullPath = Path.Combine(
            _storageRoot,
            storagePath.Replace("/", Path.DirectorySeparatorChar.ToString()));

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException(
                "Stored file was not found.",
                fullPath);
        }

        Stream stream = new FileStream(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read);

        return Task.FromResult(stream);
    }
}
