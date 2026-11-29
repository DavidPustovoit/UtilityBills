using System.Collections.Generic;
using Var14.Domain;

namespace Var14.Application.Abstractions;

/// <summary>
/// Сховище агрегатів комунальних рахунків.
/// </summary>
public interface IUtilityBillRepository
{
    /// <summary>Додає новий рахунок до сховища.</summary>
    /// <param name="bill">Екземпляр рахунку.</param>
    void Add(UtilityBill bill);

    /// <summary>Оновлює стан наявного рахунку у сховищі.</summary>
    /// <param name="bill">Оновлений рахунок.</param>
    void Update(UtilityBill bill);

    /// <summary>Повертає рахунок за ідентифікатором або null.</summary>
    /// <param name="id">Номер рахунку.</param>
    /// <returns>Знайдений рахунок або null.</returns>
    UtilityBill? GetById(int id);

    /// <summary>Повертає всі рахунки у сховищі.</summary>
    /// <returns>Колекція рахунків лише для читання.</returns>
    IReadOnlyList<UtilityBill> GetAll();

    /// <summary>Генерує наступний вільний номер рахунку.</summary>
    /// <returns>Додатний унікальний номер рахунку.</returns>
    int GetNextId();

    /// <summary>Зберігає поточні зміни на постійний носій.</summary>
    void SaveChanges();
}
