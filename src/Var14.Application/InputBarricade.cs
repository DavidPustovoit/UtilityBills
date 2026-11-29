using System;
using System.Globalization;
using Var14.Application.Errors;
using Var14.Domain;

namespace Var14.Application.Validation;

/// <summary>
/// Барикада валідації зовнішніх рядкових даних на межі прикладного шару.
/// </summary>
public static class InputBarricade
{
    /// <summary>Максимальна довжина кодів та ідентифікаторів.</summary>
    public const int MaxCodeLength = 32;

    /// <summary>Максимальне допустиме значення показника лічильника.</summary>
    public const decimal MaxReadingValue = 1_000_000m;

    private const NumberStyles DecimalInputStyles =
        NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;

    /// <summary>
    /// Перевіряє та формує показник лічильника з рядкових даних користувача чи файлу.
    /// </summary>
    /// <param name="serviceCode">Код послуги.</param>
    /// <param name="previousStr">Попередній показник у вигляді рядка.</param>
    /// <param name="currentStr">Поточний показник у вигляді рядка.</param>
    /// <param name="readingDate">Дата фіксації показника.</param>
    /// <returns>Успішний результат із <see cref="MeterReading"/> або повідомлення про помилку.</returns>
    public static Result<MeterReading> ParseMeterReading(
        string? serviceCode,
        string? previousStr,
        string? currentStr,
        DateOnly readingDate)
    {
        Result<string> codeResult = ParseRequiredCode(serviceCode, "Код послуги");
        if (!codeResult.IsSuccess)
        {
            return Result.Fail<MeterReading>(codeResult.Error);
        }

        Result<decimal> prevResult = ParseNonNegativeDecimal(previousStr, "Попередній показник");
        if (!prevResult.IsSuccess)
        {
            return Result.Fail<MeterReading>(prevResult.Error);
        }

        Result<decimal> currResult = ParseNonNegativeDecimal(currentStr, "Поточний показник");
        if (!currResult.IsSuccess)
        {
            return Result.Fail<MeterReading>(currResult.Error);
        }

        if (currResult.Value < prevResult.Value)
        {
            return Result.Fail<MeterReading>(
                "Поточний показник не може бути меншим за попередній.");
        }

        var reading = new MeterReading(
            codeResult.Value!.ToUpperInvariant(),
            prevResult.Value,
            currResult.Value,
            readingDate);
        return Result.Ok(reading);
    }

    /// <summary>
    /// Перевіряє обов'язковий текстовий код або номер будинку.
    /// </summary>
    /// <param name="raw">Вхідний рядок.</param>
    /// <param name="fieldName">Назва поля для повідомлення про помилку.</param>
    /// <returns>Очищений непорожній код або помилка валідації.</returns>
    public static Result<string> ParseRequiredCode(string? raw, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result.Fail<string>($"Поле '{fieldName}' не може бути порожнім.");
        }

        string trimmed = raw.Trim();
        if (trimmed.Length > MaxCodeLength)
        {
            return Result.Fail<string>(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Поле '{fieldName}' не може перевищувати {MaxCodeLength} символів."));
        }

        return Result.Ok(trimmed);
    }

    /// <summary>
    /// Перевіряє числовий ідентифікатор рахунку.
    /// </summary>
    /// <param name="raw">Рядкове представлення номера рахунку.</param>
    /// <returns>Додатне ціле число або помилка валідації.</returns>
    public static Result<int> ParseBillId(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result.Fail<int>("Номер рахунку не може бути порожнім.");
        }

        bool parsed = int.TryParse(
            raw.Trim(),
            NumberStyles.Integer,
            CultureInfo.InvariantCulture,
            out int id);

        if (!parsed || id <= 0)
        {
            return Result.Fail<int>("Номер рахунку має бути додатним цілим числом.");
        }

        return Result.Ok(id);
    }

    /// <summary>
    /// Розбирає розрахунковий місяць у форматі РРРР-ММ.
    /// </summary>
    /// <param name="raw">Рядок із періодом (наприклад, 2026-11).</param>
    /// <returns>Перше число обраного місяця або помилка формату.</returns>
    public static Result<DateOnly> ParseBillingMonth(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result.Fail<DateOnly>("Період звіту не може бути порожнім.");
        }

        bool parsed = DateOnly.TryParseExact(
            raw.Trim(),
            "yyyy-MM",
            CultureInfo.InvariantCulture,
            DateTimeStyles.None,
            out DateOnly monthStart);

        if (!parsed)
        {
            return Result.Fail<DateOnly>(
                "Некоректний формат періоду, очікується РРРР-ММ (наприклад, 2026-11).");
        }

        return Result.Ok(monthStart);
    }

    /// <summary>
    /// Розбирає текстове позначення стану рахунку.
    /// </summary>
    /// <param name="raw">Назва стану (Draft, Issued, Paid, Cancelled, Archived).</param>
    /// <returns>Значення перелічення або помилка.</returns>
    public static Result<UtilityBillStatus> ParseBillStatus(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result.Fail<UtilityBillStatus>("Стан рахунку не може бути порожнім.");
        }

        bool parsed = Enum.TryParse(raw.Trim(), ignoreCase: true, out UtilityBillStatus status);
        if (!parsed || !Enum.IsDefined(status))
        {
            return Result.Fail<UtilityBillStatus>($"Невідомий стан рахунку: '{raw.Trim()}'.");
        }

        return Result.Ok(status);
    }

    private static Result<decimal> ParseNonNegativeDecimal(string? raw, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(raw))
        {
            return Result.Fail<decimal>($"Поле '{fieldName}' не може бути порожнім.");
        }

        string normalized = raw.Trim().Replace(',', '.');
        bool parsed = decimal.TryParse(
            normalized,
            DecimalInputStyles,
            CultureInfo.InvariantCulture,
            out decimal value);

        if (!parsed || value < 0m)
        {
            return Result.Fail<decimal>(
                $"Поле '{fieldName}' має бути невід'ємним числом.");
        }

        if (value > MaxReadingValue)
        {
            return Result.Fail<decimal>(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Поле '{fieldName}' не може перевищувати {MaxReadingValue}."));
        }

        return Result.Ok(value);
    }
}
