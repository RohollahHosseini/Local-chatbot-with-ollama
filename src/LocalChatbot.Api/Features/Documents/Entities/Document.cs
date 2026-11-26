namespace LocalChatbot.Api.Features.Documents.Entities;

public sealed class Document
{
    public Guid Id { get; private set; }

    public string FileName { get; private set; } = null!;

    public string StoredFileName { get; private set; } = null!;

    public string ContentType { get; private set; } = null!;

    public long SizeInBytes { get; private set; }

    public string StoragePath { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    private Document()
    {
    }

    public static Document Create(
        string fileName,
        string storedFileName,
        string contentType,
        long sizeInBytes,
        string storagePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(storedFileName);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentType);
        ArgumentException.ThrowIfNullOrWhiteSpace(storagePath);

        if (sizeInBytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(sizeInBytes));

        return new Document
        {
            Id = Guid.NewGuid(),
            FileName = fileName,
            StoredFileName = storedFileName,
            ContentType = contentType,
            SizeInBytes = sizeInBytes,
            StoragePath = storagePath,
            CreatedAt = DateTimeOffset.UtcNow
        };
    }
}
