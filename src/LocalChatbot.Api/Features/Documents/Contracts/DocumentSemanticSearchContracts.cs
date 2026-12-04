namespace LocalChatbot.Api.Features.Documents.Contracts
{
    public sealed record DocumentSemanticSearchRequest(
        string Query,
        int TopK = 5);
}
