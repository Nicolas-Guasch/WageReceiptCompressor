using System.Globalization;
using WageReceiptCompressor.Models;

namespace WageReceiptCompressor.Services;

public sealed class PdfVerifier
{
    private static readonly TimeSpan CommandTimeout = TimeSpan.FromMinutes(2);

    private readonly ProcessRunner _processRunner;
    private readonly AppLogger _logger;
    private readonly ToolPaths _toolPaths;
    private readonly AppText _text;

    public PdfVerifier(ProcessRunner processRunner, AppLogger logger, ToolPaths toolPaths, AppText text)
    {
        _processRunner = processRunner;
        _logger = logger;
        _toolPaths = toolPaths;
        _text = text;
    }

    public async Task<VerificationResult> VerifyAsync(
        string inputPdfPath,
        string outputPdfPath,
        string workingDirectory,
        CancellationToken cancellationToken = default)
    {
        await CheckPdfAsync(inputPdfPath, _text.OriginalPdfLabel, allowWarnings: true, cancellationToken).ConfigureAwait(false);
        await CheckPdfAsync(outputPdfPath, _text.CompressedPdfLabel, allowWarnings: false, cancellationToken).ConfigureAwait(false);

        var inputPages = await GetPageCountAsync(inputPdfPath, _text.OriginalPdfLabel, cancellationToken).ConfigureAwait(false);
        var outputPages = await GetPageCountAsync(outputPdfPath, _text.CompressedPdfLabel, cancellationToken).ConfigureAwait(false);
        _logger.Log($"Input page count: {inputPages}");
        _logger.Log($"Output page count: {outputPages}");

        if (inputPages != outputPages)
        {
            throw new PdfOperationException(_text.VerificationPageCountChanged);
        }

        var inputTextPath = Path.Combine(workingDirectory, "input-text.txt");
        var outputTextPath = Path.Combine(workingDirectory, "output-text.txt");

        await ExtractTextAsync(inputPdfPath, inputTextPath, _text.OriginalPdfLabel, cancellationToken).ConfigureAwait(false);
        await ExtractTextAsync(outputPdfPath, outputTextPath, _text.CompressedPdfLabel, cancellationToken).ConfigureAwait(false);

        var originalHash = Hashing.Sha256File(inputTextPath);
        var outputHash = Hashing.Sha256File(outputTextPath);
        _logger.Log($"Original extracted text SHA-256: {originalHash}");
        _logger.Log($"Output extracted text SHA-256: {outputHash}");

        if (!string.Equals(originalHash, outputHash, StringComparison.Ordinal))
        {
            throw new PdfOperationException(_text.VerificationTextMismatch);
        }

        return new VerificationResult(
            Success: true,
            PageCount: inputPages,
            OriginalTextHash: originalHash,
            OutputTextHash: outputHash,
            Message: _text.SuccessMessage(inputPages));
    }

    private async Task CheckPdfAsync(
        string pdfPath,
        string label,
        bool allowWarnings,
        CancellationToken cancellationToken)
    {
        var result = await _processRunner.RunAsync(
            _toolPaths.QpdfExe,
            ["--check", pdfPath],
            CommandTimeout,
            cancellationToken).ConfigureAwait(false);
        _logger.LogProcessResult(result);

        if (result.TimedOut)
        {
            throw new PdfOperationException(_text.VerificationValidationTimedOut);
        }

        if (result.ExitCode == 0)
        {
            return;
        }

        if (allowWarnings && result.ExitCode == 3)
        {
            _logger.Log($"qpdf reported warnings for {label}; continuing because warnings are allowed for the original PDF.");
            return;
        }

        throw new PdfOperationException(_text.PdfValidationFailed(label));
    }

    private async Task<int> GetPageCountAsync(string pdfPath, string label, CancellationToken cancellationToken)
    {
        var result = await _processRunner.RunAsync(
            _toolPaths.QpdfExe,
            ["--show-npages", pdfPath],
            CommandTimeout,
            cancellationToken).ConfigureAwait(false);
        _logger.LogProcessResult(result);

        if (result.TimedOut)
        {
            throw new PdfOperationException(_text.VerificationPageCountTimedOut);
        }

        if (!result.Succeeded)
        {
            throw new PdfOperationException(_text.PageCountCouldNotBeRead(label));
        }

        var text = result.StandardOutput.Trim();
        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var pageCount))
        {
            throw new PdfOperationException(_text.PageCountCouldNotBeRead(label));
        }

        return pageCount;
    }

    private async Task ExtractTextAsync(
        string pdfPath,
        string textPath,
        string label,
        CancellationToken cancellationToken)
    {
        var result = await _processRunner.RunAsync(
            _toolPaths.GhostscriptExe,
            [
                "-q",
                "-dNOPAUSE",
                "-dBATCH",
                "-sDEVICE=txtwrite",
                $"-sOutputFile={textPath}",
                pdfPath
            ],
            CommandTimeout,
            cancellationToken).ConfigureAwait(false);
        _logger.LogProcessResult(result);

        if (result.TimedOut)
        {
            throw new PdfOperationException(_text.VerificationTextExtractionTimedOut);
        }

        if (!result.Succeeded || !File.Exists(textPath))
        {
            throw new PdfOperationException(_text.TextCouldNotBeExtracted(label));
        }
    }
}
