using WageReceiptCompressor.Models;

namespace WageReceiptCompressor.Services;

public sealed class PdfCompressor
{
    private static readonly TimeSpan CommandTimeout = TimeSpan.FromMinutes(2);

    private readonly ProcessRunner _processRunner;
    private readonly AppLogger _logger;
    private readonly ToolPaths _toolPaths;
    private readonly AppText _text;

    public PdfCompressor(ProcessRunner processRunner, AppLogger logger, ToolPaths toolPaths, AppText text)
    {
        _processRunner = processRunner;
        _logger = logger;
        _toolPaths = toolPaths;
        _text = text;
    }

    public async Task<CompressionResult> CompressAsync(
        string inputPdfPath,
        string workingDirectory,
        IProgress<string>? progress,
        CancellationToken cancellationToken = default)
    {
        Directory.CreateDirectory(workingDirectory);

        var tempCompressedPdf = Path.Combine(workingDirectory, "temp-compressed.pdf");
        var tempFinalPdf = Path.Combine(workingDirectory, "temp-final.pdf");
        var inputSize = new FileInfo(inputPdfPath).Length;

        _logger.Log($"Input size: {inputSize} bytes ({AppLogger.FormatBytes(inputSize)})");

        progress?.Report(_text.CompressingPdf);
        var ghostscriptResult = await _processRunner.RunAsync(
            _toolPaths.GhostscriptExe,
            [
                "-q",
                "-dNOPAUSE",
                "-dBATCH",
                "-sDEVICE=pdfwrite",
                "-dCompatibilityLevel=1.6",
                "-dDetectDuplicateImages=true",
                "-dDownsampleColorImages=false",
                "-dDownsampleGrayImages=false",
                "-dDownsampleMonoImages=false",
                $"-sOutputFile={tempCompressedPdf}",
                inputPdfPath
            ],
            CommandTimeout,
            cancellationToken).ConfigureAwait(false);
        _logger.LogProcessResult(ghostscriptResult);

        if (ghostscriptResult.TimedOut)
        {
            throw new PdfOperationException(_text.CompressionTimedOut);
        }

        if (!ghostscriptResult.Succeeded || !File.Exists(tempCompressedPdf))
        {
            throw new PdfOperationException(_text.CompressionFailed);
        }

        progress?.Report(_text.OptimizingPdf);
        var qpdfResult = await _processRunner.RunAsync(
            _toolPaths.QpdfExe,
            [
                "--linearize",
                tempCompressedPdf,
                tempFinalPdf
            ],
            CommandTimeout,
            cancellationToken).ConfigureAwait(false);
        _logger.LogProcessResult(qpdfResult);

        if (qpdfResult.TimedOut)
        {
            throw new PdfOperationException(_text.OptimizationTimedOut);
        }

        if (!qpdfResult.Succeeded || !File.Exists(tempFinalPdf))
        {
            throw new PdfOperationException(_text.OptimizationFailed);
        }

        var outputSize = new FileInfo(tempFinalPdf).Length;
        _logger.Log($"Temporary compressed size: {outputSize} bytes ({AppLogger.FormatBytes(outputSize)})");

        return new CompressionResult(workingDirectory, tempCompressedPdf, tempFinalPdf, inputSize, outputSize);
    }
}
