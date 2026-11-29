using System.Collections.Generic;

namespace Var14.Domain;

/// <summary>
/// Знімок стану рахунку для відновлення агрегату зі сховища.
/// </summary>
/// <param name="Status">Збережений стан рахунку.</param>
/// <param name="TotalAmount">Збережена підсумкова сума рахунку.</param>
/// <param name="Lines">Перелік позицій рахунку.</param>
public sealed record BillStateSnapshot(
    UtilityBillStatus Status,
    decimal TotalAmount,
    IReadOnlyList<BillLine> Lines);
