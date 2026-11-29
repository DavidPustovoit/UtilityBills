using System;

namespace Var14.Application.Abstractions;

/// <summary>
/// Журнал подій застосунку з трьома рівнями деталізації без персональних даних.
/// </summary>
public interface IAppLogger
{
    /// <summary>Фіксує початок або успішне завершення сценарію.</summary>
    /// <param name="scenario">Код сценарію (наприклад, UC-01).</param>
    /// <param name="message">Текст повідомлення.</param>
    void LogInformation(string scenario, string message);

    /// <summary>Фіксує відхилену операцію або порушення бізнес-умови.</summary>
    /// <param name="scenario">Код сценарію (наприклад, UC-02).</param>
    /// <param name="message">Причина відхилення.</param>
    void LogWarning(string scenario, string message);

    /// <summary>Фіксує неочікуваний виняток із контекстом сценарію.</summary>
    /// <param name="scenario">Код сценарію.</param>
    /// <param name="message">Контекст збою.</param>
    /// <param name="exception">Виняток (за наявності).</param>
    void LogError(string scenario, string message, Exception? exception = null);
}
