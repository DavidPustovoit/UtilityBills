using System;

namespace Var14.Application.Abstractions;

/// <summary>
/// Джерело поточного часу, що підмінюється у модульних тестах.
/// </summary>
public interface IClock
{
    /// <summary>Отримує поточну дату.</summary>
    DateOnly Today { get; }

    /// <summary>Отримує поточну дату й час із часовим поясом.</summary>
    DateTimeOffset Now { get; }
}
