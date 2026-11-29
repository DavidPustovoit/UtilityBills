using System;
using Var14.Application.Abstractions;

namespace Var14.Infrastructure.Time;

/// <summary>
/// Реалізація годинника на основі системного часу операційної системи.
/// </summary>
public sealed class SystemClock : IClock
{
    /// <inheritdoc />
    public DateOnly Today => DateOnly.FromDateTime(DateTime.Today);

    /// <inheritdoc />
    public DateTimeOffset Now => DateTimeOffset.Now;
}
