using System.Collections.ObjectModel;

namespace WageReceiptCompressor.Models;

public sealed record ProcessResult(
    string Executable,
    IReadOnlyList<string> Arguments,
    int? ExitCode,
    string StandardOutput,
    string StandardError,
    TimeSpan Elapsed,
    bool TimedOut)
{
    public bool Succeeded => !TimedOut && ExitCode == 0;

    public string CommandLineForLog =>
        string.Join(" ", new[] { Quote(Executable) }.Concat(Arguments.Select(Quote)));

    public static ProcessResult Create(
        string executable,
        IEnumerable<string> arguments,
        int? exitCode,
        string standardOutput,
        string standardError,
        TimeSpan elapsed,
        bool timedOut)
    {
        return new ProcessResult(
            executable,
            new ReadOnlyCollection<string>(arguments.ToArray()),
            exitCode,
            standardOutput,
            standardError,
            elapsed,
            timedOut);
    }

    private static string Quote(string value)
    {
        if (value.Length == 0)
        {
            return "\"\"";
        }

        return value.Any(char.IsWhiteSpace) ? $"\"{value.Replace("\"", "\\\"")}\"" : value;
    }
}
