namespace WageReceiptCompressor.Models;

public sealed record VerificationResult(
    bool Success,
    int PageCount,
    string OriginalTextHash,
    string OutputTextHash,
    string Message);
