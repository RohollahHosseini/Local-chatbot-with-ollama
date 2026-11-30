namespace LocalChatbot.Api.Features.Documents.Services;

public sealed class TextChunker : ITextChunker
{
    private const int ChunkSize = 1200;
    private const int ChunkOverlap = 150;

    private static readonly char[] Boundaries =
    [
        '\n',
        ' ',
        '.',
        '!',
        '?',
        '؟',
        '۔'
    ];

    public IReadOnlyList<DocumentTextChunk> Chunk(
        int pageNumber,
        string text)
    {
        var chunks = new List<DocumentTextChunk>();

        if (string.IsNullOrWhiteSpace(text))
            return chunks;

        var start = 0;
        var chunkIndex = 0;

        while (start < text.Length)
        {
            var end = Math.Min(
                start + ChunkSize,
                text.Length);

            if (end < text.Length)
            {
                var searchLength = end - start;

                var boundaryIndex = text.LastIndexOfAny(
                    Boundaries,
                    end - 1,
                    searchLength);

                // Avoid creating very small chunks.
                if (boundaryIndex > start + ChunkSize * 0.7)
                {
                    end = boundaryIndex + 1;
                }
            }

            var chunkText = text[start..end].Trim();

            if (!string.IsNullOrWhiteSpace(chunkText))
            {
                chunks.Add(new DocumentTextChunk(
                    pageNumber,
                    chunkIndex++,
                    chunkText));
            }

            if (end >= text.Length)
                break;

            var nextStart = Math.Max(
                start + 1,
                end - ChunkOverlap);

            // Avoid starting in the middle of a word.
            while (nextStart < end &&
                   !char.IsWhiteSpace(text[nextStart]))
            {
                nextStart++;
            }

            start = nextStart;
        }

        return chunks;
    }
}
