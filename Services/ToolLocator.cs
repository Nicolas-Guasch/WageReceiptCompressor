using WageReceiptCompressor.Models;

namespace WageReceiptCompressor.Services;

public sealed class ToolLocator
{
    private readonly string _baseDirectory;
    private readonly AppSettings _settings;
    private readonly AppText _text;

    public ToolLocator(AppText? text = null, string? baseDirectory = null)
    {
        _baseDirectory = baseDirectory ?? AppContext.BaseDirectory;
        _settings = AppSettings.Load(_baseDirectory);
        _text = text ?? AppText.For(_settings.Language);
    }

    public ToolPaths Locate()
    {
        var ghostscript = LocateGhostscript();
        if (ghostscript is null)
        {
            throw new PdfOperationException(_text.GhostscriptNotFound);
        }

        var qpdf = LocateQpdf();
        if (qpdf is null)
        {
            throw new PdfOperationException(_text.QpdfNotFound);
        }

        return new ToolPaths(ghostscript, qpdf);
    }

    private string? LocateGhostscript()
    {
        foreach (var candidate in GhostscriptCandidates())
        {
            if (IsFile(candidate))
            {
                return Path.GetFullPath(candidate);
            }
        }

        return null;
    }

    private string? LocateQpdf()
    {
        foreach (var candidate in QpdfCandidates())
        {
            if (IsFile(candidate))
            {
                return Path.GetFullPath(candidate);
            }
        }

        return null;
    }

    private IEnumerable<string> GhostscriptCandidates()
    {
        yield return Path.Combine(_baseDirectory, "tools", "ghostscript", "bin", "gswin64c.exe");

        if (!string.IsNullOrWhiteSpace(_settings.GhostscriptPath))
        {
            yield return _settings.GhostscriptPath;
        }

        var envGhostscript = Environment.GetEnvironmentVariable("GHOSTSCRIPT_EXE");
        if (!string.IsNullOrWhiteSpace(envGhostscript))
        {
            yield return envGhostscript;
        }

        foreach (var candidate in InstalledGhostscriptCandidates(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "gswin64c.exe"))
        {
            yield return candidate;
        }

        foreach (var candidate in InstalledGhostscriptCandidates(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            "gswin32c.exe"))
        {
            yield return candidate;
        }
    }

    private IEnumerable<string> QpdfCandidates()
    {
        yield return Path.Combine(_baseDirectory, "tools", "qpdf", "bin", "qpdf.exe");

        if (!string.IsNullOrWhiteSpace(_settings.QpdfPath))
        {
            yield return _settings.QpdfPath;
        }

        foreach (var candidate in PathLookup("qpdf.exe"))
        {
            yield return candidate;
        }
    }

    private static IEnumerable<string> InstalledGhostscriptCandidates(string programFilesPath, string executableName)
    {
        if (string.IsNullOrWhiteSpace(programFilesPath))
        {
            return [];
        }

        var gsRoot = Path.Combine(programFilesPath, "gs");
        if (!Directory.Exists(gsRoot))
        {
            return [];
        }

        try
        {
            return Directory.EnumerateFiles(gsRoot, executableName, SearchOption.AllDirectories)
                .Where(path => string.Equals(Path.GetFileName(Path.GetDirectoryName(path)), "bin", StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(ExtractGhostscriptVersion)
                .ThenByDescending(path => path, StringComparer.OrdinalIgnoreCase)
                .ToArray();
        }
        catch (IOException)
        {
            return [];
        }
        catch (UnauthorizedAccessException)
        {
            return [];
        }
    }

    private static Version ExtractGhostscriptVersion(string executablePath)
    {
        var versionText = Directory.GetParent(executablePath)?.Parent?.Name;
        if (string.IsNullOrWhiteSpace(versionText))
        {
            return new Version(0, 0);
        }

        var digits = new string(versionText.Where(ch => char.IsDigit(ch) || ch == '.').ToArray()).Trim('.');
        if (string.IsNullOrWhiteSpace(digits))
        {
            return new Version(0, 0);
        }

        var parts = digits.Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Take(4)
            .ToList();
        while (parts.Count < 2)
        {
            parts.Add("0");
        }

        return Version.TryParse(string.Join('.', parts), out var version) ? version : new Version(0, 0);
    }

    private static IEnumerable<string> PathLookup(string executableName)
    {
        var path = Environment.GetEnvironmentVariable("PATH");
        if (string.IsNullOrWhiteSpace(path))
        {
            yield break;
        }

        foreach (var directory in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            string candidate;
            try
            {
                candidate = Path.Combine(directory, executableName);
            }
            catch (ArgumentException)
            {
                continue;
            }

            yield return candidate;
        }
    }

    private static bool IsFile(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return false;
        }

        try
        {
            return File.Exists(path);
        }
        catch (ArgumentException)
        {
            return false;
        }
        catch (NotSupportedException)
        {
            return false;
        }
    }
}
