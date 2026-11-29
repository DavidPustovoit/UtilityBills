namespace Var14.Domain;

/// <summary>
/// Стан комунального рахунку в життєвому циклі документа.
/// </summary>
public enum UtilityBillStatus
{
    /// <summary>Чернетка, відкрита для внесення показників лічильників.</summary>
    Draft = 0,

    /// <summary>Виставлений рахунок із зафіксованою сумою до сплати.</summary>
    Issued = 1,

    /// <summary>Оплачений рахунок.</summary>
    Paid = 2,

    /// <summary>Скасований рахунок.</summary>
    Cancelled = 3,

    /// <summary>Архівний рахунок після завершення розрахунків.</summary>
    Archived = 4
}
