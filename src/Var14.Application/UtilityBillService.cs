using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Var14.Application.Abstractions;
using Var14.Application.Errors;
using Var14.Application.Models;
using Var14.Domain;

namespace Var14.Application.Services;

/// <summary>
/// Прикладний сервіс керування показами лічильників, нарахуванням і станами рахунків.
/// </summary>
public sealed class UtilityBillService
{
    private const string ScenarioReadings = "UC-01";
    private const string ScenarioIssue = "UC-02";
    private const string ScenarioLifecycle = "UC-03";
    private const string ScenarioSearch = "UC-04";
    private const int MoneyDecimalPlaces = 2;

    private readonly IUtilityBillRepository _bills;
    private readonly ISubscriberRepository _subscribers;
    private readonly ITariffCatalog _tariffs;
    private readonly IPricingPolicy _pricing;
    private readonly IClock _clock;
    private readonly IAppLogger _logger;

    /// <summary>
    /// Ініціалізує прикладний сервіс усіма необхідними залежностями.
    /// </summary>
    /// <param name="bills">Сховище комунальних рахунків.</param>
    /// <param name="subscribers">Довідник абонентів.</param>
    /// <param name="tariffs">Довідник тарифів послуг.</param>
    /// <param name="pricing">Політика розрахунку платежів.</param>
    /// <param name="clock">Джерело поточного часу.</param>
    /// <param name="logger">Журнал подій застосунку.</param>
    public UtilityBillService(
        IUtilityBillRepository bills,
        ISubscriberRepository subscribers,
        ITariffCatalog tariffs,
        IPricingPolicy pricing,
        IClock clock,
        IAppLogger logger)
    {
        _bills = bills ?? throw new ArgumentNullException(nameof(bills));
        _subscribers = subscribers ?? throw new ArgumentNullException(nameof(subscribers));
        _tariffs = tariffs ?? throw new ArgumentNullException(nameof(tariffs));
        _pricing = pricing ?? throw new ArgumentNullException(nameof(pricing));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Реєструє показники лічильника в активній чернетці рахунку абонента (UC-01).
    /// </summary>
    /// <param name="subscriberId">Особовий номер абонента.</param>
    /// <param name="reading">Валідовані показники лічильника.</param>
    /// <returns>Оновлена чернетка рахунку або повідомлення про помилку.</returns>
    public Result<UtilityBill> RecordMeterReading(string subscriberId, MeterReading reading)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(subscriberId);
        ArgumentNullException.ThrowIfNull(reading);

        _logger.LogInformation(ScenarioReadings, $"Старт внесення показника для {subscriberId}.");

        Subscriber? subscriber = _subscribers.GetById(subscriberId);
        if (subscriber is null)
        {
            _logger.LogWarning(ScenarioReadings, $"Абонента {subscriberId} не знайдено.");
            return Result.Fail<UtilityBill>($"Абонента з кодом '{subscriberId}' не знайдено.");
        }

        return AddReadingToDraft(subscriber, reading);
    }

    /// <summary>
    /// Додає показники лічильника безпосередньо до вказаного рахунку за номером.
    /// </summary>
    /// <param name="billId">Номер рахунку.</param>
    /// <param name="reading">Валідовані показники лічильника.</param>
    /// <returns>Оновлений рахунок або помилка відсутності.</returns>
    public Result<UtilityBill> RecordMeterReadingForBill(int billId, MeterReading reading)
    {
        ArgumentNullException.ThrowIfNull(reading);
        _logger.LogInformation(
            ScenarioReadings,
            string.Create(CultureInfo.InvariantCulture, $"Додавання показника у рахунок #{billId}."));

        UtilityBill? bill = _bills.GetById(billId);
        if (bill is null)
        {
            return LogMissingBill(ScenarioReadings, billId);
        }

        return AppendLineAndSave(bill, reading);
    }

    /// <summary>
    /// Нараховує суму до сплати за сходинками тарифу й пільгами та виставляє рахунок (UC-02).
    /// </summary>
    /// <param name="billId">Номер рахунку в стані чернетки.</param>
    /// <returns>Виставлений рахунок або помилка пошуку.</returns>
    public Result<UtilityBill> IssueAndCalculateBill(int billId)
    {
        _logger.LogInformation(
            ScenarioIssue,
            string.Create(CultureInfo.InvariantCulture, $"Нарахування платежу для рахунку #{billId}."));

        UtilityBill? bill = _bills.GetById(billId);
        if (bill is null)
        {
            return LogMissingBill(ScenarioIssue, billId);
        }

        Subscriber? subscriber = _subscribers.GetById(bill.SubscriberId);
        if (subscriber is null)
        {
            _logger.LogWarning(ScenarioIssue, $"Абонента {bill.SubscriberId} не знайдено.");
            return Result.Fail<UtilityBill>($"Абонента '{bill.SubscriberId}' не знайдено.");
        }

        decimal total = CalculateTotal(bill, subscriber.Privilege);
        return ApplyTransition(ScenarioIssue, bill, () => bill.Issue(total));
    }

    /// <summary>
    /// Фіксує оплату виставленого рахунку (UC-03).
    /// </summary>
    /// <param name="billId">Номер рахунку.</param>
    /// <returns>Оплачений рахунок або помилка пошуку.</returns>
    public Result<UtilityBill> PayBill(int billId)
    {
        _logger.LogInformation(
            ScenarioLifecycle,
            string.Create(CultureInfo.InvariantCulture, $"Спроба оплати рахунку #{billId}."));

        UtilityBill? bill = _bills.GetById(billId);
        return bill is null
            ? LogMissingBill(ScenarioLifecycle, billId)
            : ApplyTransition(ScenarioLifecycle, bill, bill.Pay);
    }

    /// <summary>
    /// Скасовує рахунок у стані чернетки або виставлений до оплати (UC-03).
    /// </summary>
    /// <param name="billId">Номер рахунку.</param>
    /// <returns>Скасований рахунок або помилка пошуку.</returns>
    public Result<UtilityBill> CancelBill(int billId)
    {
        _logger.LogInformation(
            ScenarioLifecycle,
            string.Create(CultureInfo.InvariantCulture, $"Спроба скасування рахунку #{billId}."));

        UtilityBill? bill = _bills.GetById(billId);
        return bill is null
            ? LogMissingBill(ScenarioLifecycle, billId)
            : ApplyTransition(ScenarioLifecycle, bill, bill.Cancel);
    }

    /// <summary>
    /// Передає оплачений рахунок в архівний стан (UC-03).
    /// </summary>
    /// <param name="billId">Номер оплаченого рахунку.</param>
    /// <returns>Архівне представлення рахунку або помилка пошуку.</returns>
    public Result<ArchivedUtilityBill> ArchiveBill(int billId)
    {
        _logger.LogInformation(
            ScenarioLifecycle,
            string.Create(CultureInfo.InvariantCulture, $"Спроба архівування рахунку #{billId}."));

        UtilityBill? bill = _bills.GetById(billId);
        if (bill is null)
        {
            _logger.LogWarning(
                ScenarioLifecycle,
                string.Create(CultureInfo.InvariantCulture, $"Рахунок #{billId} не знайдено."));
            return Result.Fail<ArchivedUtilityBill>(
                string.Create(CultureInfo.InvariantCulture, $"Рахунок #{billId} не знайдено."));
        }

        return ExecuteArchive(bill);
    }

    /// <summary>
    /// Виконує пошук рахунків за заданою комбінацією критеріїв (UC-04).
    /// </summary>
    /// <param name="criteria">Набір фільтрів пошуку.</param>
    /// <returns>Впорядкований за номером список відповідних рахунків.</returns>
    public IReadOnlyList<UtilityBill> SearchBills(BillSearchCriteria criteria)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        _logger.LogInformation(ScenarioSearch, "Пошук рахунків за критеріями.");

        var matches = _bills.GetAll()
            .Where(bill => MatchesCriteria(bill, criteria))
            .OrderBy(bill => bill.Id)
            .ToList();

        _logger.LogInformation(
            ScenarioSearch,
            string.Create(CultureInfo.InvariantCulture, $"Пошук завершено, знайдено: {matches.Count}."));
        return matches;
    }

    /// <summary>
    /// Обчислює попередню суму рахунку згідно з поточною політикою ціноутворення.
    /// </summary>
    /// <param name="bill">Рахунок для обчислення.</param>
    /// <param name="privilege">Категорія пільги абонента.</param>
    /// <returns>Округлена сума до сплати.</returns>
    public decimal CalculateTotal(UtilityBill bill, PrivilegeCategory privilege)
    {
        ArgumentNullException.ThrowIfNull(bill);

        decimal sum = 0m;
        foreach (var line in bill.Lines)
        {
            sum += _pricing.CalculateLineAmount(line, privilege);
        }

        return Math.Round(sum, MoneyDecimalPlaces, MidpointRounding.AwayFromZero);
    }

    private Result<UtilityBill> AddReadingToDraft(Subscriber subscriber, MeterReading reading)
    {
        UtilityBill? existingDraft = _bills.GetAll().FirstOrDefault(
            b => string.Equals(b.SubscriberId, subscriber.Id, StringComparison.OrdinalIgnoreCase)
                && b.Status == UtilityBillStatus.Draft);

        bool isNew = existingDraft is null;
        UtilityBill bill = existingDraft ?? new UtilityBill(_bills.GetNextId(), subscriber.Id, _clock.Today);

        Result<UtilityBill> result = AppendLine(bill, reading);
        if (!result.IsSuccess)
        {
            return result;
        }

        if (isNew)
        {
            _bills.Add(bill);
        }
        else
        {
            _bills.Update(bill);
        }

        _bills.SaveChanges();
        return result;
    }

    private Result<UtilityBill> AppendLineAndSave(UtilityBill bill, MeterReading reading)
    {
        Result<UtilityBill> result = AppendLine(bill, reading);
        if (!result.IsSuccess)
        {
            return result;
        }

        _bills.Update(bill);
        _bills.SaveChanges();
        return result;
    }

    private Result<UtilityBill> AppendLine(UtilityBill bill, MeterReading reading)
    {
        ServiceTariff? tariff = _tariffs.GetByCode(reading.ServiceCode);
        if (tariff is null)
        {
            _logger.LogWarning(ScenarioReadings, $"Послугу {reading.ServiceCode} не знайдено.");
            return Result.Fail<UtilityBill>($"Послугу '{reading.ServiceCode}' не знайдено.");
        }

        var line = new BillLine(tariff.Code, tariff.Name, reading.ConsumedVolume, tariff.BaseRate);
        try
        {
            bill.AddLine(line);
        }
        catch (DomainRuleException ex)
        {
            _logger.LogWarning(ScenarioReadings, ex.Message);
            throw;
        }

        _logger.LogInformation(
            ScenarioReadings,
            string.Create(CultureInfo.InvariantCulture, $"Додано позицію {tariff.Code} у рахунок #{bill.Id}."));
        return Result.Ok(bill);
    }

    private Result<UtilityBill> ApplyTransition(string scenario, UtilityBill bill, Action transition)
    {
        try
        {
            transition();
        }
        catch (DomainRuleException ex)
        {
            _logger.LogWarning(scenario, ex.Message);
            throw;
        }

        _bills.Update(bill);
        _bills.SaveChanges();
        _logger.LogInformation(
            scenario,
            string.Create(CultureInfo.InvariantCulture, $"Рахунок #{bill.Id} переведено у стан {bill.Status}."));
        return Result.Ok(bill);
    }

    private Result<ArchivedUtilityBill> ExecuteArchive(UtilityBill bill)
    {
        ArchivedUtilityBill archived;
        try
        {
            archived = bill.Archive(_clock.Today);
        }
        catch (DomainRuleException ex)
        {
            _logger.LogWarning(ScenarioLifecycle, ex.Message);
            throw;
        }

        _bills.Update(bill);
        _bills.SaveChanges();
        _logger.LogInformation(
            ScenarioLifecycle,
            string.Create(CultureInfo.InvariantCulture, $"Рахунок #{bill.Id} перенесено в архів."));
        return Result.Ok(archived);
    }

    private Result<UtilityBill> LogMissingBill(string scenario, int billId)
    {
        string message = string.Create(CultureInfo.InvariantCulture, $"Рахунок #{billId} не знайдено.");
        _logger.LogWarning(scenario, message);
        return Result.Fail<UtilityBill>(message);
    }

    private bool MatchesCriteria(UtilityBill bill, BillSearchCriteria criteria)
    {
        if (criteria.Status.HasValue && bill.Status != criteria.Status.Value)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(criteria.SubscriberId)
            && !string.Equals(bill.SubscriberId, criteria.SubscriberId, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        if (criteria.BillingMonth.HasValue
            && (bill.CreatedAt.Year != criteria.BillingMonth.Value.Year
                || bill.CreatedAt.Month != criteria.BillingMonth.Value.Month))
        {
            return false;
        }

        return MatchesBuilding(bill, criteria.BuildingNumber);
    }

    private bool MatchesBuilding(UtilityBill bill, string? buildingNumber)
    {
        if (string.IsNullOrWhiteSpace(buildingNumber))
        {
            return true;
        }

        Subscriber? subscriber = _subscribers.GetById(bill.SubscriberId);
        return subscriber is not null
            && string.Equals(subscriber.Address.BuildingNumber, buildingNumber.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
