using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using WageReceiptCompressor.Models;

namespace WageReceiptCompressor.Services;

public sealed class AppLogger : IDisposable
{
    private readonly object _gate = new();
    private readonly StreamWriter _writer;

    public AppLogger()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(localAppData))
        {
            localAppData = Path.GetTempPath();
        }

        var logDirectory = Path.Combine(localAppData, "WageReceiptCompressor", "Logs");
        Directory.CreateDirectory(logDirectory);

        LogFilePath = CreateLogFilePath(logDirectory);
        _writer = new StreamWriter(new FileStream(LogFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.Read), Encoding.UTF8)
        {
            AutoFlush = true
        };

        Log("WageReceiptCompressor log started.");
        Log($"App version: {Assembly.GetExecutingAssembly().GetName().Version}");
        Log($"Windows version: {Environment.OSVersion.VersionString}");
        Log($"OS description: {RuntimeInformation.OSDescription}");
        Log($".NET runtime: {RuntimeInformation.FrameworkDescription}");
    }

    public string LogFilePath { get; }

    public void Log(string message)
    {
        lock (_gate)
        {
            _writer.WriteLine($"{DateTimeOffset.Now:O} {message}");
        }
    }

    public void LogBlankLine()
    {
        lock (_gate)
        {
            _writer.WriteLine();
        }
    }

    public void LogProcessResult(ProcessResult result)
    {
        Log("Command completed.");
        Log($"Command: {result.CommandLineForLog}");
        Log($"Timed out: {result.TimedOut}");
        Log($"Exit code: {(result.ExitCode.HasValue ? result.ExitCode.Value.ToString(CultureInfo.InvariantCulture) : "<none>")}");
        Log($"Elapsed: {result.Elapsed}");
        Log("stdout:");
        WriteBlock(result.StandardOutput);
        Log("stderr:");
        WriteBlock(result.StandardError);
        LogBlankLine();
    }

    public void LogException(Exception exception)
    {
        Log("Exception:");
        WriteBlock(exception.ToString());
    }

    public void Dispose()
    {
        lock (_gate)
        {
            _writer.Dispose();
        }
    }

    public static string FormatBytes(long bytes)
    {
        string[] units = ["B", "KB", "MB", "GB"];
        var value = (double)bytes;
        var unit = 0;
        while (value >= 1024 && unit < units.Length - 1)
        {
            value /= 1024;
            unit++;
        }

        return $"{value:0.##} {units[unit]}";
    }

    private static string CreateLogFilePath(string logDirectory)
    {
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var candidate = Path.Combine(logDirectory, $"{stamp}.log");
        if (!File.Exists(candidate))
        {
            return candidate;
        }

        for (var i = 1; i < 100; i++)
        {
            candidate = Path.Combine(logDirectory, $"{stamp}-{i:00}.log");
            if (!File.Exists(candidate))
            {
                return candidate;
            }
        }

        return Path.Combine(logDirectory, $"{stamp}-{Guid.NewGuid():N}.log");
    }

    private void WriteBlock(string value)
    {
        lock (_gate)
        {
            if (string.IsNullOrEmpty(value))
            {
                _writer.WriteLine("<empty>");
                return;
            }

            using var reader = new StringReader(value);
            string? line;
            while ((line = reader.ReadLine()) is not null)
            {
                _writer.WriteLine($"  {line}");
            }
        }
    }
}
