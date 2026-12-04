using Pgvector;

namespace LocalChatbot.Api.Features.Documents.Entities;

public sealed class DocumentChunk
{
    private const int EmbeddingDimensions = 768;

    public Guid Id { get; private set; }

    public Guid DocumentId { get; private set; }

    public int PageNumber { get; private set; }

    public int ChunkIndex { get; private set; }

    public string Text { get; private set; } = null!;

    public Vector Embedding { get; private set; } = null!;

    public DateTimeOffset CreatedAt { get; private set; }

    private DocumentChunk()
    {
    }

    public static DocumentChunk Create(
        Guid documentId,
        int pageNumber,
        int chunkIndex,
        string text,
        float[] embedding)
    {
        if (documentId == Guid.Empty)
            throw new ArgumentException(
                "Document ID cannot be empty.",
                nameof(documentId));

        if (pageNumber < 1)
            throw new ArgumentOutOfRangeException(nameof(pageNumber));

        if (chunkIndex < 0)
            throw new ArgumentOutOfRangeException(nameof(chunkIndex));

        if (string.IsNullOrWhiteSpace(text))
            throw new ArgumentException(
                "Chunk text cannot be empty.",
                nameof(text));

        ArgumentNullException.ThrowIfNull(embedding);

        if (embedding.Length != EmbeddingDimensions)
            throw new ArgumentException(
                $"Embedding must contain exactly {EmbeddingDimensions} dimensions.",
                nameof(embedding));

        return new DocumentChunk
        {
            Id = Guid.NewGuid(),
            DocumentId = documentId,
            PageNumber = pageNumber,
            ChunkIndex = chunkIndex,
            Text = text,
            Embedding = new Vector(embedding),
            CreatedAt = DateTimeOffset.UtcNow
        };
    }
}