namespace Var14.Domain;

/// <summary>
/// Категорія пільги абонента для розрахунку комунального платежу.
/// </summary>
public enum PrivilegeCategory
{
    /// <summary>Звичайний абонент без пільг (знижка 0 %).</summary>
    None = 0,

    /// <summary>Пільговик (знижка 25 %).</summary>
    Privileged = 1,

    /// <summary>Отримувач субсидії (знижка 50 %).</summary>
    Subsidy = 2
}
