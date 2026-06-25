namespace WageReceiptCompressor.Services;

public sealed class AppText
{
    private AppText(string language)
    {
        Language = language;
    }

    public string Language { get; }

    public string WindowTitle => IsSpanish ? "Compresor de Recibos de Sueldo" : "Wage Receipt Compressor";
    public string InputPdfLabel => IsSpanish ? "PDF de entrada" : "Input PDF";
    public string ChoosePdfButton => IsSpanish ? "Elegir PDF" : "Choose PDF";
    public string OutputPdfLabel => IsSpanish ? "PDF de salida" : "Output PDF";
    public string CompressButton => IsSpanish ? "Comprimir y verificar" : "Compress and Verify";
    public string Ready => IsSpanish ? "Listo." : "Ready.";
    public string OpenFolderButton => IsSpanish ? "Abrir carpeta" : "Open Folder";
    public string CopyPathButton => IsSpanish ? "Copiar ruta" : "Copy Path";
    public string PdfDialogFilter => IsSpanish ? "Archivos PDF (*.pdf)|*.pdf|Todos los archivos (*.*)|*.*" : "PDF files (*.pdf)|*.pdf|All files (*.*)|*.*";
    public string ChoosePdfTitle => IsSpanish ? "Elegir PDF" : "Choose PDF";
    public string ReplaceOutputMessage => IsSpanish ? "El archivo de salida ya existe. ¿Desea reemplazarlo?" : "The output file already exists. Replace it?";
    public string ReplaceOutputTitle => IsSpanish ? "¿Reemplazar archivo?" : "Replace output file?";
    public string FindingTools => IsSpanish ? "Buscando herramientas..." : "Finding tools...";
    public string CompressingPdf => IsSpanish ? "Comprimiendo PDF..." : "Compressing PDF...";
    public string OptimizingPdf => IsSpanish ? "Optimizando PDF..." : "Optimizing PDF...";
    public string VerifyingPdf => IsSpanish ? "Verificando PDF..." : "Verifying PDF...";
    public string Done => IsSpanish ? "Listo." : "Done.";
    public string Failed => IsSpanish ? "Error." : "Failed.";
    public string FileDoesNotExist => IsSpanish ? "El archivo seleccionado no existe." : "The selected file does not exist.";
    public string FileIsNotPdf => IsSpanish ? "El archivo seleccionado no es un PDF." : "The selected file is not a PDF.";
    public string ChooseOutputPath => IsSpanish ? "Elija una ruta para el PDF de salida." : "Choose an output PDF path.";
    public string OutputMustBePdf => IsSpanish ? "El archivo de salida debe ser un PDF." : "The output file must be a PDF.";
    public string OutputFolderDoesNotExist => IsSpanish ? "La carpeta de salida no existe." : "The output folder does not exist.";
    public string OutputMustDifferFromInput => IsSpanish ? "El archivo de salida debe ser distinto del archivo de entrada." : "The output file must be different from the input file.";
    public string OutputFolderCouldNotBeDetermined => IsSpanish ? "No se pudo determinar la carpeta de salida." : "The output folder could not be determined.";
    public string OutputCouldNotBeWrittenPermissions => IsSpanish ? "No se pudo escribir el archivo de salida. Revise los permisos de la carpeta e intente nuevamente." : "The output file could not be written. Check the folder permissions and try again.";
    public string OutputCouldNotBeWrittenLocked => IsSpanish ? "No se pudo escribir el archivo de salida. Ciérrelo si está abierto e intente nuevamente." : "The output file could not be written. Close it if it is open and try again.";
    public string CompressionFailedSeeLog => IsSpanish ? "La compresión falló. Revise el archivo de registro para ver los detalles." : "Compression failed. See the log file for details.";
    public string GhostscriptNotFound => IsSpanish ? "No se encontró Ghostscript. Instale Ghostscript o configure la ruta del ejecutable." : "Ghostscript was not found. Install Ghostscript or configure the Ghostscript executable path.";
    public string QpdfNotFound => IsSpanish ? "No se encontró qpdf. Instale qpdf o coloque qpdf.exe en tools\\qpdf\\bin." : "qpdf was not found. Install qpdf or place qpdf.exe under tools\\qpdf\\bin.";
    public string ExternalToolCouldNotStart => IsSpanish ? "No se pudo iniciar la herramienta de PDF." : "The external PDF tool could not be started.";
    public string CompressionTimedOut => IsSpanish ? "La compresión tardó demasiado. Intente nuevamente o revise el PDF seleccionado." : "Compression timed out. Try again or check the selected PDF.";
    public string CompressionFailed => IsSpanish ? "La compresión falló. Revise el archivo de registro para ver los detalles." : "Compression failed. See the log file for details.";
    public string OptimizationTimedOut => IsSpanish ? "La optimización tardó demasiado. Intente nuevamente o revise el PDF seleccionado." : "Optimization timed out. Try again or check the selected PDF.";
    public string OptimizationFailed => IsSpanish ? "La optimización falló. Revise el archivo de registro para ver los detalles." : "Optimization failed. See the log file for details.";
    public string VerificationValidationTimedOut => IsSpanish ? "La verificación falló: la validación del PDF tardó demasiado." : "Verification failed: PDF validation timed out.";
    public string VerificationPageCountTimedOut => IsSpanish ? "La verificación falló: la lectura de páginas tardó demasiado." : "Verification failed: page count timed out.";
    public string VerificationPageCountChanged => IsSpanish ? "La verificación falló: cambió la cantidad de páginas." : "Verification failed: the page count changed.";
    public string VerificationTextExtractionTimedOut => IsSpanish ? "La verificación falló: la extracción de texto tardó demasiado." : "Verification failed: text extraction timed out.";
    public string VerificationTextMismatch => IsSpanish ? "La verificación falló: el texto extraído no coincide con el original." : "Verification failed: the extracted text does not match the original.";
    public string OpenFolderFailed => IsSpanish ? "No se pudo abrir la carpeta de salida." : "The output folder could not be opened.";
    public string CopyPathFailed => IsSpanish ? "No se pudo copiar la ruta de salida." : "The output path could not be copied.";
    public string OutputPathCopied => IsSpanish ? "Ruta de salida copiada." : "Output path copied.";

    public static AppText For(string? language)
    {
        return Normalize(language) switch
        {
            "en" => new AppText("en"),
            _ => new AppText("es")
        };
    }

    public string SuccessMessage(int pages)
    {
        return IsSpanish
            ? $"Comprimido y verificado correctamente. Páginas: {pages}. El texto extraído coincide."
            : $"Compressed and verified successfully. Pages: {pages}. Extracted text matches.";
    }

    public string PdfValidationFailed(string label)
    {
        return IsSpanish
            ? $"La verificación falló: {label} no pasó la validación."
            : $"Verification failed: the {label} did not pass validation.";
    }

    public string PageCountCouldNotBeRead(string label)
    {
        return IsSpanish
            ? $"La verificación falló: no se pudo leer la cantidad de páginas para {label}."
            : $"Verification failed: the page count could not be read for the {label}.";
    }

    public string TextCouldNotBeExtracted(string label)
    {
        return IsSpanish
            ? $"La verificación falló: no se pudo extraer texto desde {label}."
            : $"Verification failed: text could not be extracted from the {label}.";
    }

    public string OriginalPdfLabel => IsSpanish ? "el PDF original" : "original PDF";
    public string CompressedPdfLabel => IsSpanish ? "el PDF comprimido" : "compressed PDF";

    private bool IsSpanish => Language == "es";

    private static string Normalize(string? language)
    {
        if (string.IsNullOrWhiteSpace(language))
        {
            return "es";
        }

        var normalized = language.Trim().ToLowerInvariant();
        if (normalized.StartsWith("en", StringComparison.Ordinal))
        {
            return "en";
        }

        if (normalized.StartsWith("es", StringComparison.Ordinal) || normalized == "spanish" || normalized == "español")
        {
            return "es";
        }

        return "es";
    }
}
