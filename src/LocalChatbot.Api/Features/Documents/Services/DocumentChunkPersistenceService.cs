using LocalChatbot.Api.Features.Documents.Entities;
using LocalChatbot.Api.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LocalChatbot.Api.Features.Documents.Services;

public sealed class DocumentChunkPersistenceService(AppDbContext dbContext)
{
    public async Task ReplaceAsync(
        Guid documentId,
        IReadOnlyList<EmbeddedDocumentChunk> chunks,
        CancellationToken cancellationToken = default)
    {
        if (documentId == Guid.Empty)
            throw new ArgumentException(
                "Document ID cannot be empty.",
                nameof(documentId));

        ArgumentNullException.ThrowIfNull(chunks);

        if (chunks.Count == 0)
            throw new ArgumentException(
                "At least one chunk is required.",
                nameof(chunks));


        var entities = chunks
    .Select(x => DocumentChunk.Create(
        documentId,
        x.PageNumber,
        x.ChunkIndex,
        x.Text,
        x.Embedding))
    .ToList();

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        await dbContext.DocumentChunks
            .Where(x => x.DocumentId == documentId)
            .ExecuteDeleteAsync(cancellationToken);

        await dbContext.DocumentChunks.AddRangeAsync(
            entities,
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);

        await transaction.CommitAsync(cancellationToken);
    }
}
