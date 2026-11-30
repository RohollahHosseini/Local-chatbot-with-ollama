namespace LocalChatbot.Api.Features.Documents.Services;


public interface IPdfTextExtractor
{
    PdfTextExtractionResult Extract(Stream pdfStream);
}
