namespace LocalChatbot.Api.Features.Documents.Services;

public sealed record PdfTextExtractionResult(
 int PageCount,
 IReadOnlyList<PdfPageText> Pages);

public sealed record PdfPageText(
    int PageNumber,
    string Text);
