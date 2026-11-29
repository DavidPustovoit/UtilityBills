using System.Collections.Generic;
using Var14.Domain;

namespace Var14.Application.Abstractions;

/// <summary>
/// Довідник чинних тарифів на комунальні послуги.
/// </summary>
public interface ITariffCatalog
{
    /// <summary>Повертає тариф за кодом послуги або null.</summary>
    /// <param name="code">Код послуги.</param>
    /// <returns>Знайдений тариф або null.</returns>
    ServiceTariff? GetByCode(string code);

    /// <summary>Повертає всі доступні тарифи послуг.</summary>
    /// <returns>Колекція тарифів лише для читання.</returns>
    IReadOnlyList<ServiceTariff> GetAll();
}
