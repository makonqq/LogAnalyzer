using System.Diagnostics.CodeAnalysis;
using System.Globalization;

namespace LogAnalyzer;

/// <summary>
/// Разбор одной строки лога формата «МЕТОД ПУТЬ СТАТУС», например «GET /index.html 200».
/// Поля разделяются любыми пробельными символами (пробелы, табуляция).
/// </summary>
public static class LogParser
{
    private static readonly HashSet<string> KnownMethods = new(StringComparer.Ordinal)
    {
        "GET", "POST", "PUT", "DELETE", "PATCH", "HEAD", "OPTIONS", "TRACE", "CONNECT",
    };

    /// <summary>
    /// Пытается разобрать строку. Никогда не бросает исключений:
    /// при неудаче возвращает false и причину в <paramref name="error"/>.
    /// </summary>
    public static bool TryParse(
        string line,
        [NotNullWhen(true)] out LogEntry? entry,
        [NotNullWhen(false)] out string? error)
    {
        entry = null;

        // null в качестве разделителей = делить по любым пробельным символам.
        string[] parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3)
        {
            error = $"ожидалось 3 поля, найдено {parts.Length}";
            return false;
        }

        string method = parts[0].ToUpperInvariant();
        if (!KnownMethods.Contains(method))
        {
            error = $"неизвестный HTTP-метод «{parts[0]}»";
            return false;
        }

        string path = parts[1];
        if (!path.StartsWith('/'))
        {
            error = $"путь «{path}» должен начинаться с «/»";
            return false;
        }

        // NumberStyles.None — только цифры: без знака, пробелов и разделителей.
        if (!int.TryParse(parts[2], NumberStyles.None, CultureInfo.InvariantCulture, out int status)
            || status < 100 || status > 599)
        {
            error = $"некорректный код статуса «{parts[2]}»";
            return false;
        }

        entry = new LogEntry(method, path, status);
        error = null;
        return true;
    }
}
