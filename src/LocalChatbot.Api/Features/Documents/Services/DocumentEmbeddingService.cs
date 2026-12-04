using LocalChatbot.Api.Infrastructure.Ollama;

namespace LocalChatbot.Api.Features.Documents.Services;
public sealed class DocumentEmbeddingService
{
    private const int BatchSize = 16;

    private readonly OllamaEmbeddingClient _embeddingClient;

    public DocumentEmbeddingService(
        OllamaEmbeddingClient embeddingClient)
    {
        _embeddingClient = embeddingClient;
    }

    public async Task<IReadOnlyList<EmbeddedDocumentChunk>>
        GenerateEmbeddingsAsync(
            IReadOnlyList<DocumentTextChunk> chunks,
            CancellationToken cancellationToken = default)
    {
        if (chunks.Count == 0)
            return [];

        if (chunks.Any(x => string.IsNullOrWhiteSpace(x.Text)))
        {
            throw new ArgumentException(
                "Chunks cannot contain empty text.",
                nameof(chunks));
        }

        var result = new List<EmbeddedDocumentChunk>(chunks.Count);

        int? expectedDimensions = null;

        for (var i = 0; i < chunks.Count; i += BatchSize)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var batch = chunks
                .Skip(i)
                .Take(BatchSize)
                .ToList();

            var texts = batch
                .Select(x => x.Text)
                .ToList();

            var embeddings = await _embeddingClient
                .GenerateEmbeddingsAsync(
                    texts,
                    cancellationToken);

            // 1. تعداد خروجی باید برابر تعداد ورودی باشد.
            if (embeddings.Count != batch.Count)
            {
                throw new InvalidOperationException(
                    $"Expected {batch.Count} embeddings, " +
                    $"but received {embeddings.Count}.");
            }

            for (var j = 0; j < batch.Count; j++)
            {
                var embedding = embeddings[j];

                // 2. هر Chunk باید یک بردار معتبر داشته باشد.
                if (embedding is null || embedding.Length == 0)
                {
                    throw new InvalidOperationException(
                        $"Invalid embedding for page " +
                        $"{batch[j].PageNumber}, " +
                        $"chunk {batch[j].ChunkIndex}.");
                }

                // 3. ابعاد بردار باید در تمام Batchها یکسان باشد.
                expectedDimensions ??= embedding.Length;

                if (embedding.Length != expectedDimensions.Value)
                {
                    throw new InvalidOperationException(
                        $"Embedding dimension mismatch. " +
                        $"Expected {expectedDimensions.Value}, " +
                        $"received {embedding.Length}.");
                }

                // 4. اطلاعات اصلی Chunk حفظ می‌شود.
                result.Add(new EmbeddedDocumentChunk(
                    PageNumber: batch[j].PageNumber,
                    ChunkIndex: batch[j].ChunkIndex,
                    Text: batch[j].Text,
                    Embedding: embedding));
            }
        }

        // 5. تمام Chunkها باید پردازش شده باشند.
        if (result.Count != chunks.Count)
        {
            throw new InvalidOperationException(
                $"Expected {chunks.Count} processed chunks, " +
                $"but received {result.Count}.");
        }

        return result;
    }
}
