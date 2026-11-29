using System;
using System.Collections.Generic;

namespace Var14.Domain;

/// <summary>
/// Незмінне архівне представлення оплаченого комунального рахунку.
/// </summary>
public sealed class ArchivedUtilityBill
{
    private readonly UtilityBill _bill;

    /// <summary>
    /// Ініціалізує архівний запис на основі закритого рахунку.
    /// </summary>
    /// <param name="bill">Рахунок, що передається до архіву.</param>
    /// <param name="archivedAt">Дата архівування.</param>
    /// <exception cref="ArgumentNullException">Параметр <paramref name="bill"/> дорівнює null.</exception>
    public ArchivedUtilityBill(UtilityBill bill, DateOnly archivedAt)
    {
        _bill = bill ?? throw new ArgumentNullException(nameof(bill));
        ArchivedAt = archivedAt;
    }

    /// <summary>Отримує дату архівування рахунку.</summary>
    public DateOnly ArchivedAt { get; }

    /// <summary>Отримує номер архівного рахунку.</summary>
    public int Id => _bill.Id;

    /// <summary>Отримує суму оплаченого рахунку.</summary>
    public decimal TotalAmount => _bill.TotalAmount;

    /// <summary>Отримує стан рахунку.</summary>
    public UtilityBillStatus Status => _bill.Status;

    /// <summary>Отримує перелік позицій рахунку.</summary>
    public IReadOnlyList<BillLine> Lines => _bill.Lines;
}
