namespace LocalChatbot.Api.Features.Documents.Services
{
    public sealed record DocumentTextChunk(
      int PageNumber,
      int ChunkIndex,
      string Text);
}
