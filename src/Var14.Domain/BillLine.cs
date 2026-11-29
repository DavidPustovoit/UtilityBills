namespace Var14.Domain;

/// <summary>
/// Незмінна позиція комунального рахунку за конкретною послугою.
/// </summary>
/// <param name="ServiceCode">Код комунальної послуги.</param>
/// <param name="ServiceName">Назва послуги.</param>
/// <param name="Volume">Спожитий обсяг послуги.</param>
/// <param name="BaseTariff">Базовий тариф за одиницю споживання.</param>
public sealed record BillLine(
    string ServiceCode,
    string ServiceName,
    decimal Volume,
    decimal BaseTariff)
{
    /// <summary>
    /// Отримує базову вартість без урахування сходинок і пільг.
    /// </summary>
    public decimal BaseAmount => Volume * BaseTariff;
}
