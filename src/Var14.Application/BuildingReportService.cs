using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Var14.Application.Abstractions;
using Var14.Application.Models;
using Var14.Domain;

namespace Var14.Application.Services;

/// <summary>
/// Сервіс формування обов'язкового звіту «Нарахування за будинком» (UC-05).
/// </summary>
public sealed class BuildingReportService
{
    private const string ScenarioReport = "UC-05";
    private const int MoneyDecimalPlaces = 2;

    private readonly IUtilityBillRepository _bills;
    private readonly ISubscriberRepository _subscribers;
    private readonly IAppLogger _logger;

    /// <summary>
    /// Ініціалізує сервіс формування звіту за будинком.
    /// </summary>
    /// <param name="bills">Сховище комунальних рахунків.</param>
    /// <param name="subscribers">Довідник абонентів.</param>
    /// <param name="logger">Журнал подій застосунку.</param>
    public BuildingReportService(
        IUtilityBillRepository bills,
        ISubscriberRepository subscribers,
        IAppLogger logger)
    {
        _bills = bills ?? throw new ArgumentNullException(nameof(bills));
        _subscribers = subscribers ?? throw new ArgumentNullException(nameof(subscribers));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Форматує звіт за будинком у вигляді текстової таблиці.
    /// </summary>
    /// <param name="report">Сформований об'єкт звіту.</param>
    /// <returns>Відформатований багаторядковий текст звіту.</returns>
    public static string FormatReport(BuildingChargesReport report)
    {
        ArgumentNullException.ThrowIfNull(report);

        var sb = new StringBuilder();
        sb.AppendLine(string.Create(
            CultureInfo.InvariantCulture,
            $"ЗВІТ: НАРАХУВАННЯ ЗА БУДИНКОМ № {report.BuildingNumber} ({report.BillingMonth:yyyy-MM})"));

        if (report.Rows.Count == 0)
        {
            sb.AppendLine("Нарахування за вказаний період відсутні.");
        }
        else
        {
            sb.AppendLine("Кв. | Особовий | Абонент | Сума, грн");
            foreach (var row in report.Rows)
            {
                string line = string.Create(
                    CultureInfo.InvariantCulture,
                    $"{row.ApartmentNumber,3} | {row.SubscriberId,-8} | "
                    + $"{row.SubscriberName,-20} | {row.TotalAmount,9:0.00}");
                sb.AppendLine(line);
            }
        }

        sb.AppendLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Разом по будинку: {report.GrandTotal:0.00} грн"));
        return sb.ToString();
    }

    /// <summary>
    /// Формує об'єкт звіту нарахувань для всіх абонентів будинку за вказаний місяць.
    /// </summary>
    /// <param name="buildingNumber">Номер будинку.</param>
    /// <param name="billingMonth">Будь-яка дата у межах звітного місяця.</param>
    /// <returns>Зведений звіт за будинком.</returns>
    public BuildingChargesReport GenerateReport(string buildingNumber, DateOnly billingMonth)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(buildingNumber);

        string normalizedBuilding = buildingNumber.Trim();
        _logger.LogInformation(
            ScenarioReport,
            string.Create(
                CultureInfo.InvariantCulture,
                $"Старт формування звіту за будинком {normalizedBuilding} ({billingMonth:yyyy-MM})."));

        IReadOnlyList<Subscriber> residents = _subscribers.GetByBuilding(normalizedBuilding);
        if (residents.Count == 0)
        {
            _logger.LogWarning(
                ScenarioReport,
                $"Абонентів у будинку {normalizedBuilding} не знайдено.");
            return new BuildingChargesReport(
                normalizedBuilding,
                billingMonth,
                Array.Empty<BuildingReportRow>(),
                0m);
        }

        var rows = BuildSortedRows(residents, billingMonth);
        decimal grandTotal = CalculateGrandTotal(rows);

        _logger.LogInformation(
            ScenarioReport,
            string.Create(
                CultureInfo.InvariantCulture,
                $"Звіт за будинком {normalizedBuilding} сформовано, записів: {rows.Count}."));

        return new BuildingChargesReport(normalizedBuilding, billingMonth, rows, grandTotal);
    }

    private static decimal CalculateGrandTotal(IReadOnlyList<BuildingReportRow> rows)
    {
        decimal total = 0m;
        foreach (var row in rows)
        {
            total += row.TotalAmount;
        }

        return Math.Round(total, MoneyDecimalPlaces, MidpointRounding.AwayFromZero);
    }

    private static bool IsReportableBill(UtilityBill bill, DateOnly month)
    {
        bool isActiveCharge = bill.Status is UtilityBillStatus.Issued
            or UtilityBillStatus.Paid
            or UtilityBillStatus.Archived;

        return isActiveCharge
            && bill.CreatedAt.Year == month.Year
            && bill.CreatedAt.Month == month.Month;
    }

    private static decimal SumSubscriberBills(
        IReadOnlyList<UtilityBill> allBills,
        string subscriberId,
        DateOnly month)
    {
        decimal sum = 0m;
        foreach (var bill in allBills)
        {
            bool isMatch = string.Equals(
                bill.SubscriberId,
                subscriberId,
                StringComparison.OrdinalIgnoreCase);

            if (isMatch && IsReportableBill(bill, month))
            {
                sum += bill.TotalAmount;
            }
        }

        return Math.Round(sum, MoneyDecimalPlaces, MidpointRounding.AwayFromZero);
    }

    private static bool HasReportableBills(
        IReadOnlyList<UtilityBill> allBills,
        string subscriberId,
        DateOnly month)
    {
        foreach (var bill in allBills)
        {
            bool isMatch = string.Equals(
                bill.SubscriberId,
                subscriberId,
                StringComparison.OrdinalIgnoreCase);

            if (isMatch && IsReportableBill(bill, month))
            {
                return true;
            }
        }

        return false;
    }

    private List<BuildingReportRow> BuildSortedRows(
        IReadOnlyList<Subscriber> residents,
        DateOnly billingMonth)
    {
        var allBills = _bills.GetAll();
        var rows = new List<BuildingReportRow>();

        foreach (var resident in residents.OrderBy(r => r.Address.ApartmentNumber))
        {
            decimal subscriberSum = SumSubscriberBills(allBills, resident.Id, billingMonth);
            if (subscriberSum > 0m || HasReportableBills(allBills, resident.Id, billingMonth))
            {
                rows.Add(new BuildingReportRow(
                    resident.Address.ApartmentNumber,
                    resident.Id,
                    resident.FullName,
                    subscriberSum));
            }
        }

        return rows;
    }
}
