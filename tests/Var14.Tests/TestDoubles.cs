using System;
using System.Collections.Generic;
using System.Linq;
using Var14.Application.Abstractions;
using Var14.Domain;

namespace Var14.Tests;

internal sealed class FakeUtilityBillRepository : IUtilityBillRepository
{
    private readonly Dictionary<int, UtilityBill> _bills = new();

    public int AddCalls { get; private set; }

    public int SaveCalls { get; private set; }

    public void Add(UtilityBill bill)
    {
        AddCalls++;
        if (!_bills.TryAdd(bill.Id, bill))
        {
            throw new InvalidOperationException("Рахунок із таким Id вже існує.");
        }
    }

    public void Update(UtilityBill bill)
    {
        if (!_bills.ContainsKey(bill.Id))
        {
            throw new InvalidOperationException("Рахунок для оновлення не знайдено.");
        }

        _bills[bill.Id] = bill;
    }

    public UtilityBill? GetById(int id) => _bills.GetValueOrDefault(id);

    public IReadOnlyList<UtilityBill> GetAll() => _bills.Values.OrderBy(b => b.Id).ToList();

    public int GetNextId() => _bills.Count == 0 ? 1 : _bills.Keys.Max() + 1;

    public void SaveChanges() => SaveCalls++;
}

internal sealed class FixedClock : IClock
{
    public FixedClock(DateOnly today)
    {
        Today = today;
        Now = new DateTimeOffset(today.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero);
    }

    public DateOnly Today { get; }

    public DateTimeOffset Now { get; }
}

internal sealed class FakeSubscriberRepository : ISubscriberRepository
{
    private readonly Dictionary<string, Subscriber> _subscribers =
        new(StringComparer.OrdinalIgnoreCase);

    public void Seed(Subscriber subscriber) => _subscribers[subscriber.Id] = subscriber;

    public Subscriber? GetById(string id) => _subscribers.GetValueOrDefault(id);

    public IReadOnlyList<Subscriber> GetByBuilding(string buildingNumber)
        => _subscribers.Values
            .Where(s => string.Equals(
                s.Address.BuildingNumber,
                buildingNumber,
                StringComparison.OrdinalIgnoreCase))
            .OrderBy(s => s.Address.ApartmentNumber)
            .ToList();

    public IReadOnlyList<Subscriber> GetAll() => _subscribers.Values.ToList();
}

internal sealed class FakeTariffCatalog : ITariffCatalog
{
    private readonly Dictionary<string, ServiceTariff> _tariffs =
        new(StringComparer.OrdinalIgnoreCase);

    public void Seed(ServiceTariff tariff) => _tariffs[tariff.Code] = tariff;

    public ServiceTariff? GetByCode(string code) => _tariffs.GetValueOrDefault(code);

    public IReadOnlyList<ServiceTariff> GetAll() => _tariffs.Values.ToList();
}

internal sealed class RecordingAppLogger : IAppLogger
{
    public List<(string Level, string Scenario, string Message)> Entries { get; } = new();

    public void LogInformation(string scenario, string message)
        => Entries.Add(("Information", scenario, message));

    public void LogWarning(string scenario, string message)
        => Entries.Add(("Warning", scenario, message));

    public void LogError(string scenario, string message, Exception? exception = null)
        => Entries.Add(("Error", scenario, message));
}
