namespace LocalChatbot.Api.Features.Documents.Contracts
{
    public sealed record DocumentEmbeddingProcessResponse(
    int PageCount,
    int ChunkCount,
    int ProcessedChunkCount,
    int EmbeddingDimensions,
    bool AllChunksProcessed,
    bool AllDimensionsMatch,
    IReadOnlyList<EmbeddedChunkPreview> Chunks);

    public sealed record EmbeddedChunkPreview(
        int PageNumber,
        int ChunkIndex,
        int TextLength,
        int EmbeddingDimensions,
        float[] EmbeddingPreview);
}
