using System.Globalization;
using System.IO;
using System.Text;
using Microsoft.Extensions.Logging;

namespace Clinora.UI.Bootstrap;

/// <summary>Appends warnings and errors to a daily file under the local application data folder.</summary>
internal sealed class FileLoggerProvider : ILoggerProvider
{
    // Shared, because the start-up code logs before the services exist.
    private static readonly Lock Gate = new();
    private static readonly TimeSpan Retention = TimeSpan.FromDays(30);

    public static string Folder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Clinora", "logs");

    /// <summary>Deletes log files older than the retention period.</summary>
    internal static void RemoveOld(string folder, DateTime now)
    {
        try
        {
            foreach (var file in new DirectoryInfo(folder).EnumerateFiles("clinora-*.log")
                         .Where(f => f.LastWriteTime < now - Retention))
            {
                file.Delete();
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // No folder yet, or a file in use: tried again at the next start.
        }
    }

    public ILogger CreateLogger(string categoryName) => new FileLogger(categoryName);

    public void Dispose()
    {
    }

    private static void Write(string line)
    {
        try
        {
            lock (Gate)
            {
                Directory.CreateDirectory(Folder);
                var file = Path.Combine(
                    Folder, string.Create(CultureInfo.InvariantCulture, $"clinora-{DateTime.Now:yyyyMMdd}.log"));
                File.AppendAllText(file, line + Environment.NewLine, Encoding.UTF8);
            }
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            // Logging must never take the application down.
        }
    }

    private sealed class FileLogger(string category) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel is >= LogLevel.Warning and not LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                var details = exception is null ? string.Empty : Environment.NewLine + exception;
                Write(string.Create(
                    CultureInfo.InvariantCulture,
                    $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} [{logLevel}] {category}: {formatter(state, exception)}{details}"));
            }
        }
    }
}
