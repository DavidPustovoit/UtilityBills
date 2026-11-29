using Var14.Domain;

namespace Var14.Application.Abstractions;

/// <summary>
/// Політика розрахунку вартості комунальної послуги з урахуванням пільг.
/// </summary>
public interface IPricingPolicy
{
    /// <summary>
    /// Обчислює підсумкову вартість позиції рахунку для заданої категорії пільги.
    /// </summary>
    /// <param name="line">Позиція комунального рахунку.</param>
    /// <param name="privilege">Категорія пільги абонента.</param>
    /// <returns>Округлена сума до сплати у гривнях.</returns>
    decimal CalculateLineAmount(BillLine line, PrivilegeCategory privilege);
}
