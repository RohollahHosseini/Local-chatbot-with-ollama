namespace LocalChatbot.Api.Features.Documents.Services
{
    public sealed record EmbeddedDocumentChunk(
        int PageNumber,
        int ChunkIndex,
        string Text,
        float[] Embedding);
}
