using System.Text.RegularExpressions;
using MotoManualAI.Models;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace MotoManualAI.Services;

public sealed class ManualService : IManualService
{
    private readonly string _manualDirectory;
    private readonly int _chunkSizeCharacters;
    private readonly int _chunkOverlapCharacters;

    public ManualService(IConfiguration configuration, IWebHostEnvironment environment)
    {
        var configuredDirectory = configuration["Manuals:Directory"] ?? "../manuals";
        _manualDirectory = Path.GetFullPath(configuredDirectory, environment.ContentRootPath);
        _chunkSizeCharacters = configuration.GetValue("Chunking:ChunkSizeCharacters", 2000);
        _chunkOverlapCharacters = configuration.GetValue("Chunking:OverlapCharacters", 200);

        if (_chunkSizeCharacters <= 0 ||
            _chunkOverlapCharacters < 0 ||
            _chunkOverlapCharacters >= _chunkSizeCharacters)
        {
            throw new InvalidOperationException(
                "Chunking overlap must be non-negative and smaller than the chunk size.");
        }
    }

    public async Task<ManualIndexResponse> IndexAsync(
        ManualIndexRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.ManualFileName) ||
            !string.Equals(
                Path.GetFileName(request.ManualFileName),
                request.ManualFileName,
                StringComparison.Ordinal) ||
            !string.Equals(
                Path.GetExtension(request.ManualFileName),
                ".pdf",
                StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Provide a PDF file name without a directory path.",
                nameof(request.ManualFileName));
        }

        var filePath = Path.Combine(_manualDirectory, request.ManualFileName);
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(
                $"Manual '{request.ManualFileName}' was not found in the manuals folder.");
        }

        var pdfBytes = await File.ReadAllBytesAsync(filePath, cancellationToken);
        using var document = PdfDocument.Open(pdfBytes);
        var chunks = new List<ManualChunkResponse>();
        var chunkStep = _chunkSizeCharacters - _chunkOverlapCharacters;

        foreach (var page in document.GetPages())
        {
            var pageText = Regex.Replace(
                ContentOrderTextExtractor.GetText(page),
                @"\s+",
                " ")
                .Trim();

            var pageChunkIndex = 0;
            for (var start = 0; start < pageText.Length; start += chunkStep)
            {
                var length = Math.Min(_chunkSizeCharacters, pageText.Length - start);
                chunks.Add(new ManualChunkResponse(
                    $"{request.ManualFileName}:page-{page.Number}:chunk-{pageChunkIndex}",
                    request.Bike,
                    request.Model,
                    request.ManualFileName,
                    page.Number,
                    pageText.Substring(start, length)));
                pageChunkIndex++;
            }
        }

        if (chunks.Count == 0)
        {
            throw new ManualHasNoExtractableTextException(
                "The PDF contains no extractable text. Scanned PDFs are not supported because OCR is outside this phase.");
        }

        return new ManualIndexResponse(
            request.ManualFileName,
            request.Bike,
            request.Model,
            chunks.Count,
            chunks);
    }
}
