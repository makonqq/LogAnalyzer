namespace LogAnalyzer;

/// <summary>Одна корректно разобранная строка лога: метод, путь и код ответа.</summary>
public sealed record LogEntry(string Method, string Path, int StatusCode);
