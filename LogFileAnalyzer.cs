namespace LogAnalyzer;

/// <summary>Проходит по строкам лога и собирает статистику.</summary>
public static class LogFileAnalyzer
{
    /// <summary>
    /// Читает файл построчно (потоково, не загружая целиком в память).
    /// Ошибки открытия/чтения файла пробрасываются наружу — их обрабатывает вызывающий код.
    /// </summary>
    public static LogStatistics AnalyzeFile(string path) => Analyze(File.ReadLines(path));

    /// <summary>Анализ произвольной последовательности строк (удобно для тестов).</summary>
    public static LogStatistics Analyze(IEnumerable<string> lines)
    {
        var stats = new LogStatistics();
        long lineNumber = 0;

        foreach (string line in lines)
        {
            lineNumber++;

            if (string.IsNullOrWhiteSpace(line))
            {
                stats.AddEmptyLine();
                continue;
            }

            if (LogParser.TryParse(line, out LogEntry? entry, out string? error))
            {
                stats.AddEntry(entry);
            }
            else
            {
                // Битую строку не роняем программу — считаем и идём дальше.
                stats.AddBrokenLine(lineNumber, line, error);
            }
        }

        return stats;
    }
}
