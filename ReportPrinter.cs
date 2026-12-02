using System.Globalization;
using System.Net;
using System.Text;

namespace LogAnalyzer;

/// <summary>Вывод статистики в виде текстовых таблиц.</summary>
public static class ReportPrinter
{
    private const string CountHeader = "Кол-во";
    private const string ShareHeader = "Доля";
    private const int ShareWidth = 6;          // «100.0%»
    private const int MaxPathWidth = 60;
    private const int MaxSampleWidth = 70;

    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static void Print(string filePath, LogStatistics stats, int topCount, TextWriter output)
    {
        output.WriteLine($"Анализ лог-файла: {filePath}");
        output.WriteLine(new string('=', 60));
        SummaryLine(output, "Всего строк в файле:", stats.TotalLines);
        SummaryLine(output, "  корректных запросов:", stats.ValidRequests);
        SummaryLine(output, "  пустых строк:", stats.EmptyLines);
        SummaryLine(output, "  битых строк (пропущено):", stats.BrokenLines);

        if (stats.ValidRequests == 0)
        {
            output.WriteLine();
            output.WriteLine("Корректных запросов не найдено — статистику строить не по чему.");
        }
        else
        {
            long total = stats.ValidRequests;

            PrintTable(output, "Запросы по методам:", "Метод",
                stats.MethodsByCount().Select(p => (p.Key, p.Value)), total);

            PrintTable(output, "Запросы по статусам:", "Статус",
                stats.StatusesByCode().Select(p => (StatusLabel(p.Key), p.Value)), total);

            var top = stats.TopPaths(topCount)
                .Select((p, i) => ($"{i + 1,2}. {Truncate(Sanitize(p.Key), MaxPathWidth)}", p.Value));
            PrintTable(output,
                $"Топ-{topCount} самых частых путей (уникальных путей всего: {stats.UniquePaths}):",
                "Путь", top, total);
        }

        PrintBrokenSamples(output, stats);
    }

    private static void SummaryLine(TextWriter output, string label, long value) =>
        output.WriteLine($"{label,-28}{value.ToString(Inv),8}");

    private static void PrintTable(
        TextWriter output, string title, string keyHeader,
        IEnumerable<(string Key, long Count)> rows, long total)
    {
        var list = rows.ToList();
        output.WriteLine();
        output.WriteLine(title);
        if (list.Count == 0)
        {
            output.WriteLine("  (нет данных)");
            return;
        }

        int keyWidth = Math.Max(keyHeader.Length, list.Max(r => r.Key.Length));
        int countWidth = Math.Max(CountHeader.Length, list.Max(r => r.Count.ToString(Inv).Length));

        output.WriteLine($"  {keyHeader.PadRight(keyWidth)}  {CountHeader.PadLeft(countWidth)}  {ShareHeader.PadLeft(ShareWidth)}");
        output.WriteLine($"  {new string('-', keyWidth)}  {new string('-', countWidth)}  {new string('-', ShareWidth)}");

        foreach (var (key, count) in list)
        {
            output.WriteLine(
                $"  {key.PadRight(keyWidth)}  {count.ToString(Inv).PadLeft(countWidth)}  {Percent(count, total).PadLeft(ShareWidth)}");
        }
    }

    private static void PrintBrokenSamples(TextWriter output, LogStatistics stats)
    {
        if (stats.BrokenLines == 0)
        {
            return;
        }

        output.WriteLine();
        output.WriteLine(
            $"Примеры битых строк (показано {stats.BrokenSamples.Count} из {stats.BrokenLines.ToString(Inv)}):");
        foreach (BrokenLine b in stats.BrokenSamples)
        {
            string text = Truncate(Sanitize(b.Text), MaxSampleWidth);
            output.WriteLine($"  строка {b.LineNumber.ToString(Inv)}: \"{text}\" — {b.Reason}");
        }
    }

    /// <summary>«404 NotFound» — код плюс имя из перечисления HttpStatusCode, если оно известно.</summary>
    private static string StatusLabel(int code)
    {
        string? name = Enum.GetName((HttpStatusCode)code);
        return name is null ? code.ToString(Inv) : $"{code.ToString(Inv)} {name}";
    }

    private static string Percent(long part, long total) =>
        (part * 100.0 / total).ToString("0.0", Inv) + "%";

    private static string Truncate(string text, int maxLength) =>
        text.Length <= maxLength ? text : text[..(maxLength - 1)] + "…";

    /// <summary>Заменяет управляющие символы, чтобы мусор из битых строк не портил консоль.</summary>
    private static string Sanitize(string text)
    {
        var sb = new StringBuilder(text.Length);
        foreach (char c in text)
        {
            sb.Append(char.IsControl(c) ? '?' : c);
        }
        return sb.ToString();
    }
}
