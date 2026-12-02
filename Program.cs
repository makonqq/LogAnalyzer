using System.Text;

namespace LogAnalyzer;

internal static class Program
{
    private const int ExitOk = 0;
    private const int ExitUsageError = 1;
    private const int ExitFileError = 2;
    private const int TopPathsCount = 10;

    private static int Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        if (args.Length == 1 && args[0] is "-h" or "--help" or "/?")
        {
            PrintUsage(Console.Out);
            return ExitOk;
        }

        if (args.Length != 1 || string.IsNullOrWhiteSpace(args[0]))
        {
            Console.Error.WriteLine("Ошибка: нужно передать ровно один аргумент — путь к лог-файлу.");
            PrintUsage(Console.Error);
            return ExitUsageError;
        }

        string path = args[0];

        if (Directory.Exists(path))
        {
            return Fail($"«{path}» — это каталог, а не файл.");
        }

        LogStatistics stats;
        try
        {
            stats = LogFileAnalyzer.AnalyzeFile(path);
        }
        // Порядок важен: более конкретные исключения раньше IOException.
        catch (FileNotFoundException)
        {
            return Fail($"файл «{path}» не найден.");
        }
        catch (DirectoryNotFoundException)
        {
            return Fail($"не найден каталог из пути «{path}».");
        }
        catch (PathTooLongException)
        {
            return Fail($"слишком длинный путь «{path}».");
        }
        catch (UnauthorizedAccessException)
        {
            return Fail($"нет прав на чтение файла «{path}».");
        }
        catch (IOException ex)
        {
            return Fail($"ошибка ввода-вывода при чтении «{path}»: {ex.Message}");
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException)
        {
            return Fail($"некорректный путь «{path}»: {ex.Message}");
        }

        ReportPrinter.Print(path, stats, TopPathsCount, Console.Out);
        return ExitOk;
    }

    private static int Fail(string message)
    {
        Console.Error.WriteLine($"Ошибка: {message}");
        return ExitFileError;
    }

    private static void PrintUsage(TextWriter writer)
    {
        writer.WriteLine("Использование: LogAnalyzer <путь к лог-файлу>");
        writer.WriteLine("Формат строки лога: МЕТОД ПУТЬ СТАТУС, например: GET /index.html 200");
    }
}
