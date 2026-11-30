namespace LocalChatbot.Api.Features.Documents.Services
{
    public interface ITextChunker
    {
        IReadOnlyList<DocumentTextChunk> Chunk(
      int pageNumber,
      string text);
    }
}
