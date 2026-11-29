namespace Var14.Domain;

/// <summary>
/// Об'єкт-значення адреси абонента в межах житлового фонду.
/// </summary>
/// <param name="BuildingNumber">Номер або шифр будинку.</param>
/// <param name="ApartmentNumber">Номер квартири.</param>
public sealed record Address(string BuildingNumber, int ApartmentNumber);
