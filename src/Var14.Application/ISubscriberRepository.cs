using System.Collections.Generic;
using Var14.Domain;

namespace Var14.Application.Abstractions;

/// <summary>
/// Довідник абонентів комунальних послуг.
/// </summary>
public interface ISubscriberRepository
{
    /// <summary>Повертає абонента за особовим номером або null.</summary>
    /// <param name="id">Особовий номер абонента.</param>
    /// <returns>Знайдений абонент або null.</returns>
    Subscriber? GetById(string id);

    /// <summary>Повертає всіх абонентів вказаного будинку.</summary>
    /// <param name="buildingNumber">Номер будинку.</param>
    /// <returns>Перелік мешканців будинку.</returns>
    IReadOnlyList<Subscriber> GetByBuilding(string buildingNumber);

    /// <summary>Повертає повний перелік абонентів.</summary>
    /// <returns>Колекція абонентів лише для читання.</returns>
    IReadOnlyList<Subscriber> GetAll();
}
