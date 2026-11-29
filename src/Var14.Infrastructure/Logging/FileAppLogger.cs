using System;
using System.Globalization;
using System.IO;
using System.Text;
using Var14.Application.Abstractions;

namespace Var14.Infrastructure.Logging;

/// <summary>
/// Файловий журнал подій застосунку з рівнями Information, Warning та Error.
/// </summary>
public sealed class FileAppLogger : IAppLogger
{
    private readonly string _logFilePath;
    private readonly IClock _clock;
    private readonly object _sync = new();

    /// <summary>
    /// Ініціалізує файловий журнал за вказаним шляхом.
    /// </summary>
    /// <param name="logFilePath">Шлях до текстового файлу журналу.</param>
    /// <param name="clock">Джерело поточного часу.</param>
    public FileAppLogger(string logFilePath, IClock clock)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logFilePath);
        _logFilePath = logFilePath;
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));

        string? directory = Path.GetDirectoryName(_logFilePath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }
    }

    /// <inheritdoc />
    public void LogInformation(string scenario, string message)
        => WriteEntry("Information", scenario, message);

    /// <inheritdoc />
    public void LogWarning(string scenario, string message)
        => WriteEntry("Warning", scenario, message);

    /// <inheritdoc />
    public void LogError(string scenario, string message, Exception? exception = null)
    {
        string details = exception is null
            ? message
            : $"{message} | {exception.GetType().Name}: {exception.Message}";
        WriteEntry("Error", scenario, details);
    }

    private void WriteEntry(string level, string scenario, string message)
    {
        string line = string.Create(
            CultureInfo.InvariantCulture,
            $"[{_clock.Now:yyyy-MM-dd HH:mm:ss}] [{level}] [{scenario}] {message}");

        lock (_sync)
        {
            File.AppendAllText(_logFilePath, line + Environment.NewLine, Encoding.UTF8);
        }
    }
}
