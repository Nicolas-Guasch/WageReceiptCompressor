namespace WageReceiptCompressor.Models;

public sealed record CompressionResult(
    string WorkingDirectory,
    string TempCompressedPdfPath,
    string TempFinalPdfPath,
    long InputSizeBytes,
    long OutputSizeBytes);
