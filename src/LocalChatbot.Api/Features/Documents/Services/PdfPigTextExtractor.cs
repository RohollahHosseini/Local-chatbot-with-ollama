using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace LocalChatbot.Api.Features.Documents.Services;

public sealed class PdfPigTextExtractor : IPdfTextExtractor
{
    public PdfTextExtractionResult Extract(Stream pdfStream)
    {
        ArgumentNullException.ThrowIfNull(pdfStream);

        if (!pdfStream.CanRead)
            throw new ArgumentException(
                "PDF stream must be readable.",
                nameof(pdfStream));

        using var document = PdfDocument.Open(pdfStream);

        var pages = document
            .GetPages()
            .Select(page => new PdfPageText(
                page.Number,
                ContentOrderTextExtractor.GetText(page)))//page.Text))//
            .ToList();

        return new PdfTextExtractionResult(
            pages.Count,
            pages);
    }
}
