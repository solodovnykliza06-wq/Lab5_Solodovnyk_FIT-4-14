using System.Text.RegularExpressions;

namespace Lab5_Solodovnyk.Services;

public record LogEntry(string Time, string Level, string Message, string Raw);

public interface ILogReaderService
{
    string LogDirectory { get; }
    Task<List<LogEntry>> ReadLastAsync(int count, string? levelCode);
}

public class LogReaderService : ILogReaderService
{
    private static readonly Regex LineRegex = new(
        @"^(\d{4}-\d{2}-\d{2} \d{2}:\d{2}:\d{2}\.\d{3}) \[(\w{3})\] (.*)$",
        RegexOptions.Compiled);

    public string LogDirectory { get; } = Path.Combine(FileSystem.AppDataDirectory, "logs");

    public async Task<List<LogEntry>> ReadLastAsync(int count, string? levelCode)
    {
        var entries = new List<LogEntry>();
        if (!Directory.Exists(LogDirectory)) return entries;

        var files = Directory.GetFiles(LogDirectory, "app-*.log").OrderBy(f => f).ToList();

        foreach (var file in files)
        {
            // файл може бути відкритий Serilog для запису, тому FileShare.ReadWrite
            using var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(stream);

            string? line;
            while ((line = await reader.ReadLineAsync()) is not null)
            {
                var match = LineRegex.Match(line);

                if (match.Success)
                {
                    entries.Add(new LogEntry(match.Groups[1].Value, match.Groups[2].Value, match.Groups[3].Value, line));
                }
                else if (entries.Count > 0)
                {
                    // продовження попереднього запису (наприклад, стек виняткy)
                    var last = entries[^1];
                    entries[^1] = last with
                    {
                        Message = last.Message + Environment.NewLine + line,
                        Raw = last.Raw + Environment.NewLine + line
                    };
                }
            }
        }

        if (!string.IsNullOrEmpty(levelCode))
            entries = entries.Where(e => e.Level == levelCode).ToList();

        // найновіші записи першими
        return entries.TakeLast(count).Reverse().ToList();
    }
}