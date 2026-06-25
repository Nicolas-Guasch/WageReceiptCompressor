namespace WageReceiptCompressor.Services;

public sealed class PdfOperationException : Exception
{
    public PdfOperationException(string message)
        : base(message)
    {
    }

    public PdfOperationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
