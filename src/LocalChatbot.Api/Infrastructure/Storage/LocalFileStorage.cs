namespace LocalChatbot.Api.Infrastructure.Storage;

public sealed class LocalFileStorage : IFileStorage
{
    private readonly string _rootPath;

    public LocalFileStorage(IConfiguration configuration)
    {
        var configuredPath = configuration["FileStorage:RootPath"];

        if (string.IsNullOrWhiteSpace(configuredPath))
            throw new InvalidOperationException(
                "FileStorage:RootPath is not configured.");

        _rootPath = Path.GetFullPath(configuredPath);

        Directory.CreateDirectory(_rootPath);
    }

    public async Task<string> SaveAsync(
        Stream content,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        var extension = Path.GetExtension(fileName);

        var now = DateTime.UtcNow;

        var relativeDirectory =
            $"{now:yyyy}/{now:MM}";

        var storedFileName =
            $"{Guid.NewGuid():N}{extension}";

        var relativePath =
            $"{relativeDirectory}/{storedFileName}";

        var fullPath = GetFullPath(relativePath);

        Directory.CreateDirectory(
            Path.GetDirectoryName(fullPath)!);

        await using var fileStream = new FileStream(
            fullPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            options: FileOptions.Asynchronous);

        await content.CopyToAsync(
            fileStream,
            cancellationToken);

        return relativePath;
    }

    public Task<Stream?> GetAsync(
        string storagePath,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var fullPath = GetFullPath(storagePath);

        if (!File.Exists(fullPath))
            return Task.FromResult<Stream?>(null);

        Stream stream = new FileStream(
            fullPath,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            bufferSize: 81920,
            options: FileOptions.Asynchronous);

        return Task.FromResult<Stream?>(stream);
    }

    public Task DeleteAsync(
        string storagePath,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var fullPath = GetFullPath(storagePath);

        if (File.Exists(fullPath))
            File.Delete(fullPath);

        return Task.CompletedTask;
    }

    private string GetFullPath(string relativePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(relativePath);

        if (Path.IsPathRooted(relativePath))
            throw new ArgumentException(
                "Absolute storage paths are not allowed.",
                nameof(relativePath));

        // Normalize separators for Windows and Linux.
        var normalizedPath = relativePath
            .Replace('\\', Path.DirectorySeparatorChar)
            .Replace('/', Path.DirectorySeparatorChar);

        var fullPath = Path.GetFullPath(
            Path.Combine(_rootPath, normalizedPath));

        var relativeToRoot = Path.GetRelativePath(
            _rootPath,
            fullPath);

        if (relativeToRoot == ".." ||
            relativeToRoot.StartsWith(
                $"..{Path.DirectorySeparatorChar}",
                StringComparison.Ordinal) ||
            Path.IsPathRooted(relativeToRoot))
        {
            throw new ArgumentException(
                "Storage path is outside the storage root.",
                nameof(relativePath));
        }

        return fullPath;
    }
}
//public sealed class LocalFileStorage : IFileStorage
//{
//    private readonly string _rootPath;

//    public LocalFileStorage(IConfiguration configuration)
//    {
//        var configuredPath = configuration["FileStorage:RootPath"];

//        if (string.IsNullOrWhiteSpace(configuredPath))
//            throw new InvalidOperationException(
//                "FileStorage:RootPath is not configured.");

//        _rootPath = Path.GetFullPath(configuredPath);

//        Directory.CreateDirectory(_rootPath);
//    }

//    public async Task<string> SaveAsync(
//        Stream content,
//        string fileName,
//        CancellationToken cancellationToken = default)
//    {
//        ArgumentNullException.ThrowIfNull(content);

//        var extension = Path.GetExtension(fileName);

//        var now = DateTime.UtcNow;

//        var relativeDirectory = Path.Combine(
//            now.ToString("yyyy"),
//            now.ToString("MM"));

//        var relativePath = Path.Combine(
//            relativeDirectory,
//            $"{Guid.NewGuid():N}{extension}");

//        var fullDirectory = Path.Combine(
//            _rootPath,
//            relativeDirectory);

//        Directory.CreateDirectory(fullDirectory);

//        var fullPath = GetFullPath(relativePath);

//        await using var fileStream = new FileStream(
//            fullPath,
//            FileMode.CreateNew,
//            FileAccess.Write,
//            FileShare.None,
//            bufferSize: 81920,
//            options: FileOptions.Asynchronous);

//        await content.CopyToAsync(fileStream, cancellationToken);

//        return relativePath;
//    }

//    public Task<Stream?> GetAsync(
//        string storagePath,
//        CancellationToken cancellationToken = default)
//    {
//        cancellationToken.ThrowIfCancellationRequested();

//        var fullPath = GetFullPath(storagePath);

//        if (!File.Exists(fullPath))
//            return Task.FromResult<Stream?>(null);

//        Stream stream = new FileStream(
//            fullPath,
//            FileMode.Open,
//            FileAccess.Read,
//            FileShare.Read,
//            bufferSize: 81920,
//            options: FileOptions.Asynchronous);

//        return Task.FromResult<Stream?>(stream);
//    }

//    public Task DeleteAsync(
//        string storagePath,
//        CancellationToken cancellationToken = default)
//    {
//        cancellationToken.ThrowIfCancellationRequested();

//        var fullPath = GetFullPath(storagePath);

//        if (File.Exists(fullPath))
//            File.Delete(fullPath);

//        return Task.CompletedTask;
//    }

//    private string GetFullPath(string relativePath)
//    {
//        if (string.IsNullOrWhiteSpace(relativePath) ||
//            Path.IsPathRooted(relativePath))
//        {
//            throw new ArgumentException(
//                "Invalid storage path.",
//                nameof(relativePath));
//        }

//        var fullPath = Path.GetFullPath(
//            Path.Combine(_rootPath, relativePath));

//        var rootWithSeparator =
//            _rootPath.TrimEnd(Path.DirectorySeparatorChar) +
//            Path.DirectorySeparatorChar;

//        if (!fullPath.StartsWith(
//                rootWithSeparator,
//                StringComparison.Ordinal))
//        {
//            throw new ArgumentException(
//                "Storage path is outside the storage root.",
//                nameof(relativePath));
//        }

//        return fullPath;
//    }
//}
