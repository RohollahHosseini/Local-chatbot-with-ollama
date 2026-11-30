using LocalChatbot.Api.Features.Documents.Services;

namespace LocalChatbot.Api.Features.Documents.Contracts;


public sealed record DocumentChunksPreviewResponse(
    int PageCount,
    int ChunkCount,
    IReadOnlyList<DocumentTextChunk> Chunks);
