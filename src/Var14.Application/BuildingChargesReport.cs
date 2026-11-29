using System;
using System.Collections.Generic;

namespace Var14.Application.Models;

/// <summary>
/// Підсумковий звіт «Нарахування за будинком» за обраний період.
/// </summary>
public sealed class BuildingChargesReport
{
    /// <summary>
    /// Ініціалізує об'єкт сформованого звіту за будинком.
    /// </summary>
    /// <param name="buildingNumber">Номер будинку.</param>
    /// <param name="billingMonth">Розрахунковий місяць.</param>
    /// <param name="rows">Рядки нарахувань абонентів, відсортовані за квартирою.</param>
    /// <param name="grandTotal">Загальна сума нарахувань по будинку.</param>
    public BuildingChargesReport(
        string buildingNumber,
        DateOnly billingMonth,
        IReadOnlyList<BuildingReportRow> rows,
        decimal grandTotal)
    {
        BuildingNumber = buildingNumber;
        BillingMonth = billingMonth;
        Rows = rows;
        GrandTotal = grandTotal;
    }

    /// <summary>Отримує номер будинку.</summary>
    public string BuildingNumber { get; }

    /// <summary>Отримує розрахунковий місяць звіту.</summary>
    public DateOnly BillingMonth { get; }

    /// <summary>Отримує перелік рядків звіту.</summary>
    public IReadOnlyList<BuildingReportRow> Rows { get; }

    /// <summary>Отримує загальну суму нарахувань по будинку.</summary>
    public decimal GrandTotal { get; }
}
