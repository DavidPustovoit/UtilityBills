using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Var14.Application;
using Var14.Application.Abstractions;
using Var14.Application.Errors;
using Var14.Application.Models;
using Var14.Application.Services;
using Var14.Application.Validation;
using Var14.Domain;

namespace Var14.App;

internal sealed class ConsoleMenu
{
    private const int PreviewLimit = 5;
    private const int MinSearchCriteriaCount = 2;

    private readonly UtilityBillService _billService;
    private readonly BuildingReportService _reportService;
    private readonly ISubscriberRepository _subscribers;
    private readonly ITariffCatalog _tariffs;
    private readonly IClock _clock;

    public ConsoleMenu(
        UtilityBillService billService,
        BuildingReportService reportService,
        ISubscriberRepository subscribers,
        ITariffCatalog tariffs,
        IClock clock)
    {
        _billService = billService;
        _reportService = reportService;
        _subscribers = subscribers;
        _tariffs = tariffs;
        _clock = clock;
    }

    public void Run()
    {
        string version = VersionInfo.Current();
        Console.WriteLine($"UtilityBills v{version} — Нарахування комунальних платежів");
        while (true)
        {
            PrintMenu();
            string choice = ReadTrimmed("Оберіть пункт меню: ");
            if (choice == "0")
            {
                Console.WriteLine("Роботу завершено.");
                return;
            }

            DispatchChoice(choice);
        }
    }

    private static void PrintMenu()
    {
        Console.WriteLine();
        Console.WriteLine("1. Внести показники лічильника (UC-01)");
        Console.WriteLine("2. Нарахувати платіж і виставити рахунок (UC-02)");
        Console.WriteLine("3. Оплатити, скасувати або архівувати рахунок (UC-03)");
        Console.WriteLine("4. Пошук рахунків за критеріями (UC-04)");
        Console.WriteLine("5. Звіт «Нарахування за будинком» (UC-05)");
        Console.WriteLine("6. Довідники абонентів і тарифів (UC-06)");
        Console.WriteLine("0. Вихід");
    }

    private static string ReadTrimmed(string prompt)
    {
        Console.Write(prompt);
        string? input = Console.ReadLine();
        return input is null ? string.Empty : input.Trim();
    }

    private static void PrintBillsTable(IReadOnlyList<UtilityBill> bills)
    {
        if (bills.Count == 0)
        {
            Console.WriteLine("Рахунків за заданими критеріями не знайдено.");
            return;
        }

        Console.WriteLine("№   | Абонент  | Дата       | Стан      | Сума, грн");
        foreach (var bill in bills)
        {
            Console.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"{bill.Id,-3} | {bill.SubscriberId,-8} | {bill.CreatedAt:yyyy-MM-dd} | "
                + $"{bill.Status,-9} | {bill.TotalAmount,9:0.00}"));
        }
    }

    private static bool TryReadSearchCriteria(out BillSearchCriteria? criteria)
    {
        criteria = null;
        int provided = 0;

        string building = ReadTrimmed("Номер будинку (або Enter — усі): ");
        if (!string.IsNullOrWhiteSpace(building))
        {
            provided++;
        }

        if (!TryReadOptionalStatus(out UtilityBillStatus? status, ref provided))
        {
            return false;
        }

        string subscriberId = ReadTrimmed("Код абонента (або Enter — усі): ");
        if (!string.IsNullOrWhiteSpace(subscriberId))
        {
            provided++;
        }

        if (!TryReadOptionalMonth(out DateOnly? month, ref provided))
        {
            return false;
        }

        if (provided < MinSearchCriteriaCount)
        {
            Console.WriteLine("Потрібно задати щонайменше два критерії пошуку.");
            return false;
        }

        criteria = new BillSearchCriteria
        {
            BuildingNumber = building,
            Status = status,
            SubscriberId = subscriberId,
            BillingMonth = month
        };
        return true;
    }

    private static bool TryReadOptionalStatus(
        out UtilityBillStatus? status,
        ref int providedCount)
    {
        status = null;
        string raw = ReadTrimmed("Стан (Draft/Issued/Paid/Cancelled/Archived або Enter): ");
        if (string.IsNullOrWhiteSpace(raw))
        {
            return true;
        }

        Result<UtilityBillStatus> parsed = InputBarricade.ParseBillStatus(raw);
        if (!parsed.IsSuccess)
        {
            Console.WriteLine($"Помилка вводу: {parsed.Error}");
            return false;
        }

        status = parsed.Value;
        providedCount++;
        return true;
    }

    private static bool TryReadOptionalMonth(
        out DateOnly? month,
        ref int providedCount)
    {
        month = null;
        string raw = ReadTrimmed("Місяць РРРР-ММ (або Enter — будь-який): ");
        if (string.IsNullOrWhiteSpace(raw))
        {
            return true;
        }

        Result<DateOnly> parsed = InputBarricade.ParseBillingMonth(raw);
        if (!parsed.IsSuccess)
        {
            Console.WriteLine($"Помилка вводу: {parsed.Error}");
            return false;
        }

        month = parsed.Value;
        providedCount++;
        return true;
    }

    private static void ExecuteSafely(Action action)
    {
        try
        {
            action();
        }
        catch (DomainRuleException ex)
        {
            Console.WriteLine($"Операцію відхилено [{ex.Rule}]: {ex.Message}");
        }
        catch (IOException ex)
        {
            Console.WriteLine($"Помилка файлового сховища: {ex.Message}");
        }
        catch (InvalidDataException ex)
        {
            Console.WriteLine($"Помилка структури даних: {ex.Message}");
        }
    }

    private static void PrintResult<T>(Result<T> result, Func<T, string> formatSuccess)
    {
        if (!result.IsSuccess)
        {
            Console.WriteLine($"Відмова: {result.Error}");
            return;
        }

        Console.WriteLine(formatSuccess(result.Value!));
    }

    private void DispatchChoice(string choice)
    {
        switch (choice)
        {
            case "1":
                HandleRecordReading();
                break;
            case "2":
                HandleIssueBill();
                break;
            case "3":
                HandleLifecycleAction();
                break;
            case "4":
                HandleSearchBills();
                break;
            case "5":
                HandleBuildingReport();
                break;
            case "6":
                HandleReferenceOverview();
                break;
            default:
                Console.WriteLine("Невідомий пункт меню. Спробуйте ще раз.");
                break;
        }
    }

    private void HandleRecordReading()
    {
        string subRaw = ReadTrimmed("Код абонента (напр. SUB-001): ");
        Result<string> subCode = InputBarricade.ParseRequiredCode(subRaw, "Код абонента");
        if (!subCode.IsSuccess)
        {
            Console.WriteLine($"Помилка вводу: {subCode.Error}");
            return;
        }

        MeterReading reading = PromptValidMeterReading();
        ExecuteSafely(() =>
        {
            Result<UtilityBill> result = _billService.RecordMeterReading(subCode.Value!, reading);
            PrintResult(result, bill => string.Create(
                CultureInfo.InvariantCulture,
                $"Додано у чернетку #{bill.Id}. Позицій: {bill.Lines.Count}."));
        });
    }

    private MeterReading PromptValidMeterReading()
    {
        while (true)
        {
            string serviceCode = ReadTrimmed(
                "Код послуги (ELEC, WATER, HOTW, GAS, HEAT, MAINT): ");
            string prevStr = ReadTrimmed("Попередній показник: ");
            string currStr = ReadTrimmed("Поточний показник: ");

            Result<MeterReading> parsed = InputBarricade.ParseMeterReading(
                serviceCode,
                prevStr,
                currStr,
                _clock.Today);

            if (parsed.IsSuccess)
            {
                return parsed.Value!;
            }

            Console.WriteLine($"Помилка вводу: {parsed.Error} Повторіть введення.");
        }
    }

    private void HandleIssueBill()
    {
        Result<int> idResult = InputBarricade.ParseBillId(ReadTrimmed("Номер рахунку (Draft): "));
        if (!idResult.IsSuccess)
        {
            Console.WriteLine($"Помилка вводу: {idResult.Error}");
            return;
        }

        ExecuteSafely(() =>
        {
            Result<UtilityBill> result = _billService.IssueAndCalculateBill(idResult.Value);
            PrintResult(result, bill => string.Create(
                CultureInfo.InvariantCulture,
                $"Рахунок #{bill.Id} виставлено. Сума до сплати: {bill.TotalAmount:0.00} грн."));
        });
    }

    private void HandleLifecycleAction()
    {
        Result<int> idResult = InputBarricade.ParseBillId(ReadTrimmed("Номер рахунку: "));
        if (!idResult.IsSuccess)
        {
            Console.WriteLine($"Помилка вводу: {idResult.Error}");
            return;
        }

        string action = ReadTrimmed("Дія (1 — Оплатити, 2 — Скасувати, 3 — Архівувати): ");
        ExecuteSafely(() => ExecuteLifecycleCommand(idResult.Value, action));
    }

    private void ExecuteLifecycleCommand(int billId, string action)
    {
        switch (action)
        {
            case "1":
                PrintResult(_billService.PayBill(billId), b => string.Create(
                    CultureInfo.InvariantCulture,
                    $"Рахунок #{b.Id} оплачено ({b.Status})."));
                break;
            case "2":
                PrintResult(_billService.CancelBill(billId), b => string.Create(
                    CultureInfo.InvariantCulture,
                    $"Рахунок #{b.Id} скасовано ({b.Status})."));
                break;
            case "3":
                PrintResult(_billService.ArchiveBill(billId), a => string.Create(
                    CultureInfo.InvariantCulture,
                    $"Рахунок #{a.Id} перенесено в архів ({a.ArchivedAt:yyyy-MM-dd})."));
                break;
            default:
                Console.WriteLine("Невідома дія. Оберіть 1, 2 або 3.");
                break;
        }
    }

    private void HandleSearchBills()
    {
        if (!TryReadSearchCriteria(out BillSearchCriteria? criteria) || criteria is null)
        {
            return;
        }

        IReadOnlyList<UtilityBill> found = _billService.SearchBills(criteria);
        PrintBillsTable(found);
    }

    private void HandleBuildingReport()
    {
        Result<string> building = InputBarricade.ParseRequiredCode(
            ReadTrimmed("Номер будинку (напр. 10А): "),
            "Номер будинку");
        if (!building.IsSuccess)
        {
            Console.WriteLine($"Помилка вводу: {building.Error}");
            return;
        }

        Result<DateOnly> month = InputBarricade.ParseBillingMonth(
            ReadTrimmed("Місяць звіту (РРРР-ММ, напр. 2026-11): "));
        if (!month.IsSuccess)
        {
            Console.WriteLine($"Помилка вводу: {month.Error}");
            return;
        }

        BuildingChargesReport report = _reportService.GenerateReport(
            building.Value!,
            month.Value);
        Console.WriteLine();
        Console.Write(BuildingReportService.FormatReport(report));
    }

    private void HandleReferenceOverview()
    {
        IReadOnlyList<Subscriber> allSubs = _subscribers.GetAll();
        IReadOnlyList<ServiceTariff> allTariffs = _tariffs.GetAll();
        Console.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Усього абонентів у довіднику data/subscribers.json: {allSubs.Count}"));

        int shown = 0;
        foreach (var sub in allSubs)
        {
            if (shown >= PreviewLimit)
            {
                break;
            }

            shown++;
            Console.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"  {sub.Id} | {sub.FullName} | буд. {sub.Address.BuildingNumber}, "
                + $"кв. {sub.Address.ApartmentNumber} | {sub.Privilege}"));
        }

        Console.WriteLine("Чинні тарифи:");
        foreach (var tariff in allTariffs)
        {
            Console.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"  {tariff.Code,-5} | {tariff.Name,-25} | "
                + $"{tariff.BaseRate:0.00} грн/{tariff.Unit}"));
        }
    }
}
