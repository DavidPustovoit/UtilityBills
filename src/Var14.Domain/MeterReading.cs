using System;

namespace Var14.Domain;

/// <summary>
/// Об'єкт-значення зафіксованих показників лічильника комунальної послуги.
/// </summary>
/// <param name="ServiceCode">Код послуги з довідника тарифів.</param>
/// <param name="PreviousValue">Попередній показник лічильника.</param>
/// <param name="CurrentValue">Поточний показник лічильника.</param>
/// <param name="ReadingDate">Дата зняття показників.</param>
public sealed record MeterReading(
    string ServiceCode,
    decimal PreviousValue,
    decimal CurrentValue,
    DateOnly ReadingDate)
{
    /// <summary>
    /// Отримує спожитий обсяг як різницю поточного та попереднього показників.
    /// </summary>
    public decimal ConsumedVolume => CurrentValue - PreviousValue;
}
