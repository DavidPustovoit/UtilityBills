namespace Var14.Application.Errors;

/// <summary>
/// Результат виконання операції або валідації без викидання винятку.
/// </summary>
/// <typeparam name="T">Тип значення у разі успіху.</typeparam>
public sealed class Result<T>
{
    internal Result(bool isSuccess, T? value, string error)
    {
        IsSuccess = isSuccess;
        Value = value;
        Error = error;
    }

    /// <summary>Отримує ознаку успішного виконання.</summary>
    public bool IsSuccess { get; }

    /// <summary>Отримує значення результату у разі успіху або null у разі помилки.</summary>
    public T? Value { get; }

    /// <summary>Отримує текст помилки або порожній рядок у разі успіху.</summary>
    public string Error { get; }
}

/// <summary>
/// Фабрика для створення екземплярів <see cref="Result{T}"/>.
/// </summary>
public static class Result
{
    /// <summary>
    /// Створює успішний результат зі значенням.
    /// </summary>
    /// <typeparam name="T">Тип значення.</typeparam>
    /// <param name="value">Значення результату.</param>
    /// <returns>Успішний результат.</returns>
    public static Result<T> Ok<T>(T value) => new(true, value, string.Empty);

    /// <summary>
    /// Створює результат із повідомленням про помилку.
    /// </summary>
    /// <typeparam name="T">Тип очікуваного значення.</typeparam>
    /// <param name="error">Текст опису помилки.</param>
    /// <returns>Неуспішний результат.</returns>
    public static Result<T> Fail<T>(string error) => new(false, default, error);
}
