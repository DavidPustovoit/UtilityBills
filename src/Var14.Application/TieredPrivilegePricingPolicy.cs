using System;
using Var14.Application.Abstractions;
using Var14.Domain;

namespace Var14.Application.Pricing;

/// <summary>
/// Профільна політика розрахунку варіанта № 14: сходинки тарифу та пільги абонентів.
/// </summary>
public sealed class TieredPrivilegePricingPolicy : IPricingPolicy
{
    /// <summary>Поріг обсягу першої сходинки тарифу.</summary>
    public const decimal FirstTierLimit = 100m;

    /// <summary>Коефіцієнт підвищення тарифу на другій сходинці (понад 100 одиниць).</summary>
    public const decimal SecondTierMultiplier = 1.5m;

    /// <summary>Ставка знижки для пільговиків (25 %).</summary>
    public const decimal PrivilegedDiscountRate = 0.25m;

    /// <summary>Ставка знижки за субсидією (50 %).</summary>
    public const decimal SubsidyDiscountRate = 0.50m;

    /// <summary>Максимальний розмір знижки на одну позицію рахунку в гривнях.</summary>
    public const decimal MaxDiscountPerLine = 2000m;

    private const int MoneyDecimalPlaces = 2;

    /// <inheritdoc />
    /// <exception cref="ArgumentNullException">Параметр <paramref name="line"/> дорівнює null.</exception>
    /// <exception cref="ArgumentOutOfRangeException">Невідоме значення <paramref name="privilege"/>.</exception>
    public decimal CalculateLineAmount(BillLine line, PrivilegeCategory privilege)
    {
        ArgumentNullException.ThrowIfNull(line);

        if (line.Volume == 0m || line.BaseTariff == 0m)
        {
            return 0m;
        }

        decimal baseCost = CalculateTieredBaseCost(line.Volume, line.BaseTariff);
        decimal discountRate = GetDiscountRate(privilege);
        decimal rawDiscount = baseCost * discountRate;
        decimal appliedDiscount = Math.Min(rawDiscount, MaxDiscountPerLine);
        decimal finalAmount = baseCost - appliedDiscount;

        return Math.Round(finalAmount, MoneyDecimalPlaces, MidpointRounding.AwayFromZero);
    }

    private static decimal CalculateTieredBaseCost(decimal volume, decimal baseTariff)
    {
        if (volume <= FirstTierLimit)
        {
            return volume * baseTariff;
        }

        decimal firstTierCost = FirstTierLimit * baseTariff;
        decimal excessVolume = volume - FirstTierLimit;
        decimal secondTierCost = excessVolume * baseTariff * SecondTierMultiplier;

        return firstTierCost + secondTierCost;
    }

    private static decimal GetDiscountRate(PrivilegeCategory privilege)
    {
        return privilege switch
        {
            PrivilegeCategory.None => 0m,
            PrivilegeCategory.Privileged => PrivilegedDiscountRate,
            PrivilegeCategory.Subsidy => SubsidyDiscountRate,
            _ => throw new ArgumentOutOfRangeException(
                nameof(privilege),
                privilege,
                "Невідома категорія пільги.")
        };
    }
}
