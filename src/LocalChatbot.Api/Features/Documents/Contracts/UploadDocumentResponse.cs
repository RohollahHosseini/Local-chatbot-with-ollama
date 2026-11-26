namespace LocalChatbot.Api.Features.Documents.Contracts;

public sealed record UploadDocumentResponse(
    Guid Id,
    string FileName,
    string ContentType,
    long SizeInBytes,
    DateTimeOffset CreatedAt);
