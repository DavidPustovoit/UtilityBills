namespace Var14.Domain;

/// <summary>
/// Довідникова сутність тарифу на комунальну послугу.
/// </summary>
public sealed class ServiceTariff
{
    /// <summary>
    /// Ініціалізує тариф послуги з базовою ставкою.
    /// </summary>
    /// <param name="code">Унікальний код послуги.</param>
    /// <param name="name">Назва комунальної послуги.</param>
    /// <param name="unit">Одиниця виміру (наприклад, кВт·год, м³).</param>
    /// <param name="baseRate">Базовий тариф за одиницю споживання у гривнях.</param>
    public ServiceTariff(string code, string name, string unit, decimal baseRate)
    {
        Code = code;
        Name = name;
        Unit = unit;
        BaseRate = baseRate;
    }

    /// <summary>Отримує унікальний код послуги.</summary>
    public string Code { get; }

    /// <summary>Отримує назву послуги.</summary>
    public string Name { get; }

    /// <summary>Отримує одиницю виміру послуги.</summary>
    public string Unit { get; }

    /// <summary>Отримує базовий тариф за одиницю у гривнях.</summary>
    public decimal BaseRate { get; }
}
