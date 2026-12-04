using LocalChatbot.Api.Infrastructure.Ollama;
using LocalChatbot.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace LocalChatbot.Api.Features.Documents.Services
{
    public sealed class DocumentSemanticSearchService(
      AppDbContext dbContext,
      OllamaEmbeddingClient embeddingClient,
      ITextNormalizer textNormalizer)
    {
        public async Task<IReadOnlyList<DocumentSemanticSearchResult>> SearchAsync(
            string query,
            int topK = 5,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(query))
                throw new ArgumentException("Search query cannot be empty.", nameof(query));

            if (topK is < 1 or > 20)
                throw new ArgumentOutOfRangeException(
                    nameof(topK),
                    "TopK must be between 1 and 20.");

            var normalizedQuery = textNormalizer.Normalize(query);

            if (string.IsNullOrWhiteSpace(normalizedQuery))
                throw new ArgumentException(
                    "Search query is empty after normalization.",
                    nameof(query));

            var queryEmbedding = await embeddingClient.GenerateEmbeddingAsync(
                normalizedQuery,
                cancellationToken);

            var queryVector = new Vector(queryEmbedding);

            var results = await (
                from chunk in dbContext.DocumentChunks.AsNoTracking()
                join document in dbContext.Documents.AsNoTracking()
                    on chunk.DocumentId equals document.Id
                let distance = chunk.Embedding.CosineDistance(queryVector)
                orderby distance
                select new
                {
                    chunk.DocumentId,
                    document.FileName,
                    chunk.PageNumber,
                    chunk.ChunkIndex,
                    chunk.Text,
                    Distance = distance
                })
                .Take(topK)
                .ToListAsync(cancellationToken);

            return results
                .Select(x => new DocumentSemanticSearchResult(
                    DocumentId: x.DocumentId,
                    FileName: x.FileName,
                    PageNumber: x.PageNumber,
                    ChunkIndex: x.ChunkIndex,
                    Text: x.Text,
                    Similarity: 1.0 - x.Distance))
                .ToList();
        }
    }

    public sealed record DocumentSemanticSearchResult(
        Guid DocumentId,
        string FileName,
        int PageNumber,
        int ChunkIndex,
        string Text,
        double Similarity);
}
