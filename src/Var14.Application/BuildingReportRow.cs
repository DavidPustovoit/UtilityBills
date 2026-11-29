namespace Var14.Application.Models;

/// <summary>
/// Рядок звіту нарахувань за будинком по окремому абоненту.
/// </summary>
/// <param name="ApartmentNumber">Номер квартири.</param>
/// <param name="SubscriberId">Особовий номер абонента.</param>
/// <param name="SubscriberName">ПІБ абонента.</param>
/// <param name="TotalAmount">Сума нарахувань за період у гривнях.</param>
public sealed record BuildingReportRow(
    int ApartmentNumber,
    string SubscriberId,
    string SubscriberName,
    decimal TotalAmount);
