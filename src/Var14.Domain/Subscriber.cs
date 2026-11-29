namespace Var14.Domain;

/// <summary>
/// Довідникова сутність абонента комунальних послуг.
/// </summary>
public sealed class Subscriber
{
    /// <summary>
    /// Ініціалізує картку абонента.
    /// </summary>
    /// <param name="id">Унікальний особовий номер абонента.</param>
    /// <param name="fullName">Прізвище та ініціали абонента.</param>
    /// <param name="address">Адреса абонента (будинок і квартира).</param>
    /// <param name="privilege">Категорія пільги абонента.</param>
    public Subscriber(
        string id,
        string fullName,
        Address address,
        PrivilegeCategory privilege)
    {
        Id = id;
        FullName = fullName;
        Address = address;
        Privilege = privilege;
    }

    /// <summary>Отримує особовий номер абонента.</summary>
    public string Id { get; }

    /// <summary>Отримує ПІБ абонента.</summary>
    public string FullName { get; }

    /// <summary>Отримує адресу абонента.</summary>
    public Address Address { get; }

    /// <summary>Отримує категорію пільги абонента.</summary>
    public PrivilegeCategory Privilege { get; }
}
