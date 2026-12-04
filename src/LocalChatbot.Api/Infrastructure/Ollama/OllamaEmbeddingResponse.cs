namespace LocalChatbot.Api.Infrastructure.Ollama;

public sealed class OllamaEmbeddingResponse
{
    public string? Model { get; set; }

    public List<float[]> Embeddings { get; set; } = [];
}
