using LocalChatbot.Api.Options;
using Microsoft.Extensions.Options;

namespace LocalChatbot.Api.Infrastructure.Ollama;

public sealed class OllamaEmbeddingClient
{
    private readonly HttpClient _httpClient;
    private readonly OllamaOptions _options;

    public OllamaEmbeddingClient(
        HttpClient httpClient,
        IOptions<OllamaOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public async Task<float[]> GenerateEmbeddingAsync(
        string text,
        CancellationToken cancellationToken = default)
    {
        var embeddings = await GenerateEmbeddingsAsync(
            [text],
            cancellationToken);

        return embeddings[0];
    }

    public async Task<List<float[]>> GenerateEmbeddingsAsync(
        IReadOnlyList<string> texts,
        CancellationToken cancellationToken = default)
    {
        if (texts.Count == 0)
            return [];

        if (texts.Any(string.IsNullOrWhiteSpace))
            throw new ArgumentException(
                "Input texts cannot contain empty values.",
                nameof(texts));

        var request = new OllamaEmbeddingRequest(
            Model: _options.EmbeddingModel,
            Input: texts);

        using var response = await _httpClient.PostAsJsonAsync(
            "api/embed",
            request,
            cancellationToken);

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<OllamaEmbeddingResponse>(
                cancellationToken: cancellationToken);

        if (result?.Embeddings is null ||
            result.Embeddings.Count != texts.Count)
        {
            throw new InvalidOperationException(
                "Ollama returned an invalid embedding response.");
        }

        var dimensions = result.Embeddings[0].Length;

        if (dimensions == 0 ||
            result.Embeddings.Any(x => x.Length != dimensions))
        {
            throw new InvalidOperationException(
                "Ollama returned embeddings with invalid dimensions.");
        }

        return result.Embeddings;
    }
}
