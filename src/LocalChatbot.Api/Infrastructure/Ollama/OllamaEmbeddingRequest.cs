namespace LocalChatbot.Api.Infrastructure.Ollama;

public sealed record OllamaEmbeddingRequest(
 string Model,
 IReadOnlyList<string> Input);
