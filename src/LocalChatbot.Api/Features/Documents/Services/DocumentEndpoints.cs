using LocalChatbot.Api.Features.Documents.Contracts;
using LocalChatbot.Api.Features.Documents.Entities;
using LocalChatbot.Api.Infrastructure.Persistence;
using LocalChatbot.Api.Infrastructure.Storage;
using Microsoft.EntityFrameworkCore;

namespace LocalChatbot.Api.Features.Documents.Services;

public static class DocumentEndpoints
{
    private const long MaxFileSize = 20 * 1024 * 1024;

    public static IEndpointRouteBuilder MapDocumentEndpoints(
        this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/documents")
            .WithTags("Documents");

        group.MapPost("/", UploadAsync)
            .WithName("UploadDocument")
            .WithSummary("Upload a PDF document")
            .Accepts<IFormFile>("multipart/form-data")
            .Produces<UploadDocumentResponse>(StatusCodes.Status201Created)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge)
            .DisableAntiforgery();

        group.MapGet("/", GetAllAsync)
            .WithName("GetAllDocuments")
            .WithSummary("Get all uploaded documents")
            .Produces<List<DocumentListItemResponse>>(StatusCodes.Status200OK);

        group.MapGet("/{id:guid}", GetByIdAsync)
       .WithName("GetDocumentById")
       .WithSummary("Get document details")
       .Produces<DocumentListItemResponse>()
       .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/{id:guid}/download", DownloadAsync)
            .WithName("DownloadDocument")
            .WithSummary("Download a PDF document")
            .Produces(StatusCodes.Status404NotFound);

        group.MapDelete("/{id:guid}", DeleteAsync)
            .WithName("DeleteDocument")
            .WithSummary("Delete a document")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/{id:guid}/extract", ExtractTextAsync)
            .WithName("ExtractDocumentText")
            .WithSummary("Extract text from a PDF document")
            .Produces<PdfTextExtractionResult>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/{id:guid}/chunks/preview", PreviewChunksAsync)
            .WithName("PreviewDocumentChunks")
            .WithSummary("Preview normalized document chunks")
            .Produces<DocumentChunksPreviewResponse>()
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/{id:guid}/process-embeddings", ProcessEmbeddingsAsync)
    .WithName("ProcessDocumentEmbeddings")
    .WithSummary("Generate embeddings for document chunks")
    .Produces<DocumentEmbeddingProcessResponse>()
    .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/search", SearchAsync)
    .WithName("SearchDocuments")
    .WithSummary("Search documents using semantic similarity")
    .Produces(StatusCodes.Status200OK)
    .Produces(StatusCodes.Status400BadRequest);

        return app;
    }

    private static async Task<IResult> UploadAsync(
        IFormFile? file,
        AppDbContext dbContext,
        IFileStorage fileStorage,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            return Results.BadRequest(new
            {
                message = "Please select a PDF file."
            });
        }

        if (file.Length > MaxFileSize)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status413PayloadTooLarge,
                title: "File is too large.",
                detail: "Maximum allowed file size is 20 MB.");
        }

        var extension = Path.GetExtension(file.FileName);

        if (!string.Equals(
                extension,
                ".pdf",
                StringComparison.OrdinalIgnoreCase))
        {
            return Results.BadRequest(new
            {
                message = "Only PDF files are allowed."
            });
        }

        // Verify the actual PDF signature.
        await using var inputStream = file.OpenReadStream();

        var header = new byte[5];

        var bytesRead = await inputStream.ReadAsync(
            header.AsMemory(),
            cancellationToken);

        if (bytesRead != 5 ||
            !header.AsSpan().SequenceEqual("%PDF-"u8))
        {
            return Results.BadRequest(new
            {
                message = "The uploaded file is not a valid PDF."
            });
        }

        // Reset stream position before saving.
        inputStream.Position = 0;

        string? storagePath = null;

        try
        {
            storagePath = await fileStorage.SaveAsync(
                inputStream,
                file.FileName,
                cancellationToken);

            var document = Document.Create(
                file.FileName,
                Path.GetFileName(storagePath),
                "application/pdf",
                file.Length,
                storagePath);

            dbContext.Documents.Add(document);

            await dbContext.SaveChangesAsync(cancellationToken);

            var response = new UploadDocumentResponse(
                document.Id,
                document.FileName,
                document.ContentType,
                document.SizeInBytes,
                document.CreatedAt);

            return Results.Created(
                $"/api/documents/{document.Id}",
                response);
        }
        catch
        {
            if (!string.IsNullOrWhiteSpace(storagePath))
            {
                try
                {
                    await fileStorage.DeleteAsync(
                        storagePath,
                        CancellationToken.None);
                }
                catch
                {
                    // Preserve the original exception.
                    // Storage cleanup can be handled separately.
                }
            }

            throw;
        }
    }

    private static async Task<IResult> GetAllAsync(
    AppDbContext dbContext,
    CancellationToken cancellationToken)
    {
        var documents = await dbContext.Documents
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAt)
            .Select(x => new DocumentListItemResponse(
                x.Id,
                x.FileName,
                x.ContentType,
                x.SizeInBytes,
                x.CreatedAt))
            .ToListAsync(cancellationToken);

        return Results.Ok(documents);
    }

    private static async Task<IResult> GetByIdAsync(
    Guid id,
    AppDbContext dbContext,
    CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents
            .AsNoTracking()
            .Where(x => x.Id == id)
            .Select(x => new DocumentListItemResponse(
                x.Id,
                x.FileName,
                x.ContentType,
                x.SizeInBytes,
                x.CreatedAt))
            .FirstOrDefaultAsync(cancellationToken);

        return document is null
            ? Results.NotFound()
            : Results.Ok(document);
    }

    private static async Task<IResult> DownloadAsync(
    Guid id,
    AppDbContext dbContext,
    IFileStorage fileStorage,
    CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);

        if (document is null)
            return Results.NotFound();

        var fileStream = await fileStorage.GetAsync(
            document.StoragePath,
            cancellationToken);

        if (fileStream is null)
            return Results.NotFound();

        return Results.File(
            fileStream,
            document.ContentType,
            document.FileName,
            enableRangeProcessing: true);
    }


    private static async Task<IResult> DeleteAsync(
    Guid id,
    AppDbContext dbContext,
    IFileStorage fileStorage,
    CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);

        if (document is null)
            return Results.NotFound();

        await fileStorage.DeleteAsync(
            document.StoragePath,
            cancellationToken);

        dbContext.Documents.Remove(document);

        await dbContext.SaveChangesAsync(cancellationToken);

        return Results.NoContent();
    }


    private static async Task<IResult> ExtractTextAsync(
    Guid id,
    AppDbContext dbContext,
    IFileStorage fileStorage,
    IPdfTextExtractor pdfTextExtractor,
    CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);

        if (document is null)
            return Results.NotFound();

        var pdfStream = await fileStorage.GetAsync(
            document.StoragePath,
            cancellationToken);

        if (pdfStream is null)
            return Results.NotFound();

        await using (pdfStream)
        {
            var result = pdfTextExtractor.Extract(pdfStream);

            return Results.Ok(result);
        }
    }

    private static async Task<IResult> PreviewChunksAsync(
    Guid id,
    AppDbContext dbContext,
    IFileStorage fileStorage,
    IPdfTextExtractor pdfTextExtractor,
    ITextNormalizer textNormalizer,
    ITextChunker textChunker,
    CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Id == id,
                cancellationToken);

        if (document is null)
            return Results.NotFound();

        var pdfStream = await fileStorage.GetAsync(
            document.StoragePath,
            cancellationToken);

        if (pdfStream is null)
            return Results.NotFound();

        await using (pdfStream)
        {
            var extractionResult = pdfTextExtractor.Extract(pdfStream);

            var chunks = extractionResult.Pages
                .SelectMany(page =>
                {
                    var normalizedText = textNormalizer.Normalize(
                        page.Text);

                    return textChunker.Chunk(
                        page.PageNumber,
                        normalizedText);
                })
                .ToList();

            var response = new DocumentChunksPreviewResponse(
                extractionResult.PageCount,
                chunks.Count,
                chunks);

            return Results.Ok(response);
        }
    }

    private static async Task<IResult> ProcessEmbeddingsAsync(
    Guid id,
    AppDbContext dbContext,
    IFileStorage fileStorage,
    IPdfTextExtractor pdfTextExtractor,
    ITextNormalizer textNormalizer,
    ITextChunker textChunker,
    DocumentEmbeddingService embeddingService,
DocumentChunkPersistenceService persistenceService,
    CancellationToken cancellationToken)
    {
        var document = await dbContext.Documents
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (document is null)
            return Results.NotFound();

        var pdfStream = await fileStorage.GetAsync(
            document.StoragePath,
            cancellationToken);

        if (pdfStream is null)
            return Results.NotFound();

        await using (pdfStream)
        {
            var extractionResult = pdfTextExtractor.Extract(pdfStream);

            var chunks = extractionResult.Pages
            .SelectMany(page =>
            {
                var normalizedText = textNormalizer.Normalize(page.Text);

                return textChunker.Chunk(
                    page.PageNumber,
                    normalizedText);
            })
            .ToList();

            if (chunks.Count == 0)
            {
                return Results.BadRequest(
                    "No text chunks were generated from the document.");
            }

            var embeddedChunks = await embeddingService
                .GenerateEmbeddingsAsync(
                    chunks,
                    cancellationToken);

            await persistenceService.ReplaceAsync(
                                                    id,
                                                    embeddedChunks,
                                                    cancellationToken);

            var dimensions = embeddedChunks[0].Embedding.Length;

            var response = new DocumentEmbeddingProcessResponse(
                PageCount: extractionResult.PageCount,
                ChunkCount: chunks.Count,
                ProcessedChunkCount: embeddedChunks.Count,
                EmbeddingDimensions: dimensions,
                AllChunksProcessed: chunks.Count == embeddedChunks.Count,
                AllDimensionsMatch: embeddedChunks.All(
                    x => x.Embedding.Length == dimensions),
                Chunks: embeddedChunks.Select(x =>
                    new EmbeddedChunkPreview(
                        PageNumber: x.PageNumber,
                        ChunkIndex: x.ChunkIndex,
                        TextLength: x.Text.Length,
                        EmbeddingDimensions: x.Embedding.Length,
                        EmbeddingPreview: x.Embedding.Take(10).ToArray()
                    )).ToList()
            );

            return Results.Ok(response);
        }
    }
    private static async Task<IResult> SearchAsync(
    DocumentSemanticSearchRequest request,
    DocumentSemanticSearchService searchService,
    CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Query))
            return Results.BadRequest("Query cannot be empty.");

        if (request.TopK is < 1 or > 20)
            return Results.BadRequest("TopK must be between 1 and 20.");

        var results = await searchService.SearchAsync(
            request.Query,
            request.TopK,
            cancellationToken);

        return Results.Ok(new
        {
            request.Query,
            Results = results
        });
    }
}