using System;
using Var14.Domain;

namespace Var14.Application.Models;

/// <summary>
/// Критерії фільтрації рахунків у сценарії пошуку.
/// </summary>
public sealed class BillSearchCriteria
{
    /// <summary>Фільтр за номером будинку абонента.</summary>
    public string? BuildingNumber { get; init; }

    /// <summary>Фільтр за станом рахунку.</summary>
    public UtilityBillStatus? Status { get; init; }

    /// <summary>Фільтр за особовим номером абонента.</summary>
    public string? SubscriberId { get; init; }

    /// <summary>Фільтр за місяцем та роком створення рахунку.</summary>
    public DateOnly? BillingMonth { get; init; }
}
