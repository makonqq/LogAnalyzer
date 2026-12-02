namespace LogAnalyzer;

/// <summary>Битая строка, сохранённая как пример для отчёта.</summary>
public sealed record BrokenLine(long LineNumber, string Text, string Reason);

/// <summary>Накопитель статистики по лог-файлу.</summary>
public sealed class LogStatistics
{
    /// <summary>Сколько битых строк сохранять как примеры (остальные только считаются).</summary>
    public const int MaxBrokenSamples = 5;

    private readonly Dictionary<string, long> _byMethod = new(StringComparer.Ordinal);
    private readonly Dictionary<int, long> _byStatus = new();
    private readonly Dictionary<string, long> _byPath = new(StringComparer.Ordinal);
    private readonly List<BrokenLine> _brokenSamples = new();

    public long ValidRequests { get; private set; }
    public long EmptyLines { get; private set; }
    public long BrokenLines { get; private set; }
    public long TotalLines => ValidRequests + EmptyLines + BrokenLines;

    public int UniquePaths => _byPath.Count;
    public IReadOnlyList<BrokenLine> BrokenSamples => _brokenSamples;

    public void AddEntry(LogEntry entry)
    {
        ValidRequests++;
        Increment(_byMethod, entry.Method);
        Increment(_byStatus, entry.StatusCode);
        Increment(_byPath, entry.Path);
    }

    public void AddEmptyLine() => EmptyLines++;

    public void AddBrokenLine(long lineNumber, string text, string reason)
    {
        BrokenLines++;
        if (_brokenSamples.Count < MaxBrokenSamples)
        {
            _brokenSamples.Add(new BrokenLine(lineNumber, text, reason));
        }
    }

    /// <summary>Методы по убыванию числа запросов (при равенстве — по алфавиту).</summary>
    public IEnumerable<KeyValuePair<string, long>> MethodsByCount() =>
        _byMethod.OrderByDescending(p => p.Value).ThenBy(p => p.Key, StringComparer.Ordinal);

    /// <summary>Статусы по возрастанию кода.</summary>
    public IEnumerable<KeyValuePair<int, long>> StatusesByCode() =>
        _byStatus.OrderBy(p => p.Key);

    /// <summary>Самые частые пути (при равенстве — по алфавиту, чтобы вывод был стабильным).</summary>
    public IEnumerable<KeyValuePair<string, long>> TopPaths(int count) =>
        _byPath.OrderByDescending(p => p.Value)
               .ThenBy(p => p.Key, StringComparer.Ordinal)
               .Take(count);

    private static void Increment<TKey>(Dictionary<TKey, long> counters, TKey key) where TKey : notnull
    {
        counters.TryGetValue(key, out long current);
        counters[key] = current + 1;
    }
}
