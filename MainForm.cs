using System.Diagnostics;
using System.Runtime.InteropServices;
using WageReceiptCompressor.Models;
using WageReceiptCompressor.Services;

namespace WageReceiptCompressor;

public sealed class MainForm : Form
{
    private readonly AppSettings _settings;
    private readonly AppText _text;

    private readonly TextBox _inputPathTextBox = new();
    private readonly Button _choosePdfButton = new();
    private readonly TextBox _outputPathTextBox = new();
    private readonly Button _compressButton = new();
    private readonly Label _statusLabel = new();
    private readonly TextBox _logTextBox = new();
    private readonly Button _openFolderButton = new();
    private readonly Button _copyPathButton = new();

    private string? _lastSuccessfulOutputPath;

    public MainForm()
    {
        _settings = AppSettings.Load(AppContext.BaseDirectory);
        _text = AppText.For(_settings.Language);
        InitializeComponent();
    }

    private void InitializeComponent()
    {
        Text = _text.WindowTitle;
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(760, 520);
        Size = new Size(860, 560);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(14),
            ColumnCount = 3,
            RowCount = 6
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 138));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        var inputLabel = new Label
        {
            Text = _text.InputPdfLabel,
            TextAlign = ContentAlignment.MiddleLeft,
            Dock = DockStyle.Fill
        };
        _inputPathTextBox.Dock = DockStyle.Fill;
        _inputPathTextBox.Margin = new Padding(3, 4, 8, 4);
        _inputPathTextBox.TextChanged += (_, _) => ResetSuccessActions();

        _choosePdfButton.Text = _text.ChoosePdfButton;
        _choosePdfButton.Dock = DockStyle.Fill;
        _choosePdfButton.Click += ChoosePdfButton_Click;

        var outputLabel = new Label
        {
            Text = _text.OutputPdfLabel,
            TextAlign = ContentAlignment.MiddleLeft,
            Dock = DockStyle.Fill
        };
        _outputPathTextBox.Dock = DockStyle.Fill;
        _outputPathTextBox.Margin = new Padding(3, 4, 8, 4);
        _outputPathTextBox.TextChanged += (_, _) => ResetSuccessActions();

        _compressButton.Text = _text.CompressButton;
        _compressButton.AutoSize = true;
        _compressButton.MinimumSize = new Size(190, 34);
        _compressButton.Click += CompressButton_Click;

        _statusLabel.Text = _text.Ready;
        _statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        _statusLabel.Dock = DockStyle.Fill;
        _statusLabel.AutoEllipsis = true;

        _logTextBox.Dock = DockStyle.Fill;
        _logTextBox.Multiline = true;
        _logTextBox.ReadOnly = true;
        _logTextBox.ScrollBars = ScrollBars.Vertical;
        _logTextBox.BackColor = SystemColors.Window;
        _logTextBox.WordWrap = true;

        _openFolderButton.Text = _text.OpenFolderButton;
        _openFolderButton.Enabled = false;
        _openFolderButton.AutoSize = true;
        _openFolderButton.MinimumSize = new Size(118, 34);
        _openFolderButton.Click += OpenFolderButton_Click;

        _copyPathButton.Text = _text.CopyPathButton;
        _copyPathButton.Enabled = false;
        _copyPathButton.AutoSize = true;
        _copyPathButton.MinimumSize = new Size(105, 34);
        _copyPathButton.Click += CopyPathButton_Click;

        var actionPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false
        };
        actionPanel.Controls.Add(_compressButton);

        var bottomPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            WrapContents = false
        };
        bottomPanel.Controls.Add(_copyPathButton);
        bottomPanel.Controls.Add(_openFolderButton);

        layout.Controls.Add(inputLabel, 0, 0);
        layout.Controls.Add(_inputPathTextBox, 1, 0);
        layout.Controls.Add(_choosePdfButton, 2, 0);
        layout.Controls.Add(outputLabel, 0, 1);
        layout.Controls.Add(_outputPathTextBox, 1, 1);
        layout.SetColumnSpan(_outputPathTextBox, 2);
        layout.Controls.Add(actionPanel, 1, 2);
        layout.SetColumnSpan(actionPanel, 2);
        layout.Controls.Add(_statusLabel, 0, 3);
        layout.SetColumnSpan(_statusLabel, 3);
        layout.Controls.Add(_logTextBox, 0, 4);
        layout.SetColumnSpan(_logTextBox, 3);
        layout.Controls.Add(bottomPanel, 0, 5);
        layout.SetColumnSpan(bottomPanel, 3);

        Controls.Add(layout);
    }

    private void ChoosePdfButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Filter = _text.PdfDialogFilter,
            Title = _text.ChoosePdfTitle
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        _inputPathTextBox.Text = dialog.FileName;
        _outputPathTextBox.Text = BuildDefaultOutputPath(dialog.FileName);
        SetStatus(_text.Ready);
    }

    private async void CompressButton_Click(object? sender, EventArgs e)
    {
        var inputPath = NormalizePath(_inputPathTextBox.Text);
        var outputPath = NormalizePath(_outputPathTextBox.Text);

        if (!ValidatePaths(inputPath, outputPath))
        {
            return;
        }

        if (File.Exists(outputPath))
        {
            var answer = MessageBox.Show(
                this,
                _text.ReplaceOutputMessage,
                _text.ReplaceOutputTitle,
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2);

            if (answer != DialogResult.Yes)
            {
                SetStatus(_text.Ready);
                return;
            }
        }

        await CompressAndVerifyAsync(inputPath, outputPath).ConfigureAwait(true);
    }

    private async Task CompressAndVerifyAsync(string inputPath, string outputPath)
    {
        AppLogger? logger = null;
        string? workingDirectory = null;
        var success = false;

        ResetSuccessActions();
        SetProcessing(true);
        ClearUiLog();

        try
        {
            logger = new AppLogger();
            logger.Log($"Input path: {inputPath}");
            logger.Log($"Output path: {outputPath}");

            ReportProgress(_text.FindingTools);
            var toolPaths = new ToolLocator(_text).Locate();
            logger.Log($"Ghostscript path: {toolPaths.GhostscriptExe}");
            logger.Log($"qpdf path: {toolPaths.QpdfExe}");

            workingDirectory = Path.Combine(Path.GetTempPath(), "WageReceiptCompressor", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(workingDirectory);
            logger.Log($"Working directory: {workingDirectory}");

            var processRunner = new ProcessRunner(_text);
            var progress = new Progress<string>(ReportProgress);
            var compressor = new PdfCompressor(processRunner, logger, toolPaths, _text);
            var compression = await compressor.CompressAsync(inputPath, workingDirectory, progress).ConfigureAwait(true);

            ReportProgress(_text.VerifyingPdf);
            var verifier = new PdfVerifier(processRunner, logger, toolPaths, _text);
            var verification = await verifier.VerifyAsync(inputPath, compression.TempFinalPdfPath, workingDirectory).ConfigureAwait(true);

            WriteVerifiedOutput(compression.TempFinalPdfPath, outputPath);
            var finalSize = new FileInfo(outputPath).Length;
            logger.Log($"Final output size: {finalSize} bytes ({AppLogger.FormatBytes(finalSize)})");
            logger.Log($"Final success: {verification.Message}");

            ReportProgress(_text.Done);
            SetStatus(verification.Message);
            _lastSuccessfulOutputPath = outputPath;
            success = true;
            SetSuccessActionsEnabled(true);
        }
        catch (PdfOperationException ex)
        {
            logger?.Log($"Final failure: {ex.Message}");
            logger?.LogException(ex);
            ShowFailure(ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            logger?.Log("Final failure: output could not be written.");
            logger?.LogException(ex);
            ShowFailure(_text.OutputCouldNotBeWrittenPermissions);
        }
        catch (IOException ex)
        {
            logger?.Log("Final failure: output could not be written.");
            logger?.LogException(ex);
            ShowFailure(_text.OutputCouldNotBeWrittenLocked);
        }
        catch (Exception ex)
        {
            logger?.Log("Final failure: unexpected error.");
            logger?.LogException(ex);
            ShowFailure(_text.CompressionFailedSeeLog);
        }
        finally
        {
            if (success && workingDirectory is not null)
            {
                TryDeleteDirectory(workingDirectory);
            }
            else if (!success && workingDirectory is not null)
            {
                logger?.Log($"Temporary diagnostic files were kept at: {workingDirectory}");
            }

            logger?.Dispose();
            SetProcessing(false);
        }
    }

    private bool ValidatePaths(string inputPath, string outputPath)
    {
        if (string.IsNullOrWhiteSpace(inputPath) || !File.Exists(inputPath))
        {
            ShowFailure(_text.FileDoesNotExist);
            return false;
        }

        if (!string.Equals(Path.GetExtension(inputPath), ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            ShowFailure(_text.FileIsNotPdf);
            return false;
        }

        if (string.IsNullOrWhiteSpace(outputPath))
        {
            ShowFailure(_text.ChooseOutputPath);
            return false;
        }

        if (!string.Equals(Path.GetExtension(outputPath), ".pdf", StringComparison.OrdinalIgnoreCase))
        {
            ShowFailure(_text.OutputMustBePdf);
            return false;
        }

        var outputDirectory = Path.GetDirectoryName(outputPath);
        if (string.IsNullOrWhiteSpace(outputDirectory) || !Directory.Exists(outputDirectory))
        {
            ShowFailure(_text.OutputFolderDoesNotExist);
            return false;
        }

        if (string.Equals(Path.GetFullPath(inputPath), Path.GetFullPath(outputPath), StringComparison.OrdinalIgnoreCase))
        {
            ShowFailure(_text.OutputMustDifferFromInput);
            return false;
        }

        return true;
    }

    private static void WriteVerifiedOutput(string verifiedTempPdfPath, string outputPath)
    {
        var outputDirectory = Path.GetDirectoryName(outputPath);
        if (string.IsNullOrWhiteSpace(outputDirectory))
        {
            throw new IOException("The output folder could not be determined.");
        }

        var stagingPath = Path.Combine(outputDirectory, $".{Path.GetFileName(outputPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            File.Copy(verifiedTempPdfPath, stagingPath, overwrite: false);

            if (File.Exists(outputPath))
            {
                File.Replace(stagingPath, outputPath, destinationBackupFileName: null, ignoreMetadataErrors: true);
            }
            else
            {
                File.Move(stagingPath, outputPath);
            }
        }
        catch
        {
            TryDeleteFile(stagingPath);
            throw;
        }
    }

    private void OpenFolderButton_Click(object? sender, EventArgs e)
    {
        if (_lastSuccessfulOutputPath is null)
        {
            return;
        }

        var folder = Path.GetDirectoryName(_lastSuccessfulOutputPath);
        if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = folder,
                UseShellExecute = true
            });
        }
        catch (Exception ex) when (ex is IOException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            ShowFailure(_text.OpenFolderFailed);
        }
    }

    private void CopyPathButton_Click(object? sender, EventArgs e)
    {
        if (_lastSuccessfulOutputPath is null)
        {
            return;
        }

        try
        {
            Clipboard.SetText(_lastSuccessfulOutputPath);
            SetStatus(_text.OutputPathCopied);
        }
        catch (Exception ex) when (ex is ExternalException or ThreadStateException)
        {
            ShowFailure(_text.CopyPathFailed);
        }
    }

    private void ReportProgress(string message)
    {
        SetStatus(message);
        AppendUiLog(message);
    }

    private void ShowFailure(string message)
    {
        SetStatus(message);
        AppendUiLog(_text.Failed);
        MessageBox.Show(this, message, _text.WindowTitle, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    private void SetProcessing(bool isProcessing)
    {
        _inputPathTextBox.Enabled = !isProcessing;
        _choosePdfButton.Enabled = !isProcessing;
        _outputPathTextBox.Enabled = !isProcessing;
        _compressButton.Enabled = !isProcessing;

        if (!isProcessing)
        {
            SetSuccessActionsEnabled(_lastSuccessfulOutputPath is not null);
        }
        else
        {
            SetSuccessActionsEnabled(false);
        }
    }

    private void SetSuccessActionsEnabled(bool enabled)
    {
        _openFolderButton.Enabled = enabled;
        _copyPathButton.Enabled = enabled;
    }

    private void ResetSuccessActions()
    {
        _lastSuccessfulOutputPath = null;
        SetSuccessActionsEnabled(false);
    }

    private void SetStatus(string message)
    {
        _statusLabel.Text = message;
    }

    private void AppendUiLog(string message)
    {
        if (_logTextBox.TextLength > 0)
        {
            _logTextBox.AppendText(Environment.NewLine);
        }

        _logTextBox.AppendText(message);
    }

    private void ClearUiLog()
    {
        _logTextBox.Clear();
    }

    private static string NormalizePath(string path)
    {
        return path.Trim().Trim('"');
    }

    private static string BuildDefaultOutputPath(string inputPath)
    {
        var directory = Path.GetDirectoryName(inputPath) ?? string.Empty;
        var fileName = $"{Path.GetFileNameWithoutExtension(inputPath)} - compressed.pdf";
        return Path.Combine(directory, fileName);
    }

    private static void TryDeleteDirectory(string directory)
    {
        try
        {
            Directory.Delete(directory, recursive: true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }
}
