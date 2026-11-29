using System;
using Var14.Application.Models;
using Var14.Application.Pricing;
using Var14.Application.Services;
using Var14.Domain;
using Xunit;

namespace Var14.Tests;

public class SearchAndReportTests
{
    private static readonly DateOnly NovDate = new(2026, 11, 15);

    private static (
        UtilityBillService BillService,
        BuildingReportService ReportService,
        FakeUtilityBillRepository Bills) CreateSut()
    {
        var bills = new FakeUtilityBillRepository();
        var subscribers = new FakeSubscriberRepository();
        subscribers.Seed(new Subscriber("SUB-001", "Абонент 10А-01", new Address("10А", 12), PrivilegeCategory.None));
        subscribers.Seed(new Subscriber("SUB-002", "Абонент 10А-02", new Address("10А", 3), PrivilegeCategory.None));
        subscribers.Seed(new Subscriber("SUB-003", "Абонент 10Б-01", new Address("10Б", 5), PrivilegeCategory.None));

        var tariffs = new FakeTariffCatalog();
        tariffs.Seed(new ServiceTariff("ELEC", "Електроенергія", "кВт·год", 10m));

        var clock = new FixedClock(NovDate);
        var logger = new RecordingAppLogger();
        var billService = new UtilityBillService(
            bills,
            subscribers,
            tariffs,
            new TieredPrivilegePricingPolicy(),
            clock,
            logger);
        var reportService = new BuildingReportService(bills, subscribers, logger);

        return (billService, reportService, bills);
    }

    private static void SeedIssuedBill(
        FakeUtilityBillRepository bills,
        int id,
        string subscriberId,
        decimal total)
    {
        var bill = new UtilityBill(id, subscriberId, NovDate);
        bill.AddLine(new BillLine("ELEC", "Електроенергія", 10m, 10m));
        bill.Issue(total);
        bills.Add(bill);
    }

    [Fact]
    public void SearchBills_EmptyResult_ReturnsEmptyList()
    {
        // Arrange
        var (billService, _, _) = CreateSut();
        var criteria = new BillSearchCriteria
        {
            BuildingNumber = "99",
            Status = UtilityBillStatus.Issued
        };

        // Act
        var found = billService.SearchBills(criteria);

        // Assert
        Assert.Empty(found);
    }

    [Fact]
    public void SearchBills_ByBuildingAndStatus_ReturnsMatchingSortedBills()
    {
        // Arrange
        var (billService, _, bills) = CreateSut();
        SeedIssuedBill(bills, 5, "SUB-002", 200m);
        SeedIssuedBill(bills, 2, "SUB-001", 300m);
        SeedIssuedBill(bills, 3, "SUB-003", 400m);

        var criteria = new BillSearchCriteria
        {
            BuildingNumber = "10А",
            Status = UtilityBillStatus.Issued
        };

        // Act
        var found = billService.SearchBills(criteria);

        // Assert
        Assert.Equal(2, found.Count);
        Assert.Equal(2, found[0].Id);
        Assert.Equal(5, found[1].Id);
    }

    [Fact]
    public void BuildBuildingReport_NoBills_ReturnsZeroTotalReport()
    {
        // Arrange
        var (_, reportService, _) = CreateSut();

        // Act
        BuildingChargesReport report = reportService.GenerateReport("10А", NovDate);

        // Assert
        Assert.Empty(report.Rows);
        Assert.Equal(0m, report.GrandTotal);
    }

    [Fact]
    public void BuildBuildingReport_SingleRecord_ReturnsFormattedRow()
    {
        // Arrange
        var (_, reportService, bills) = CreateSut();
        SeedIssuedBill(bills, 1, "SUB-001", 350.50m);

        // Act
        BuildingChargesReport report = reportService.GenerateReport("10А", NovDate);
        string text = BuildingReportService.FormatReport(report);

        // Assert
        Assert.Single(report.Rows);
        Assert.Equal(350.50m, report.GrandTotal);
        Assert.Contains("SUB-001", text, StringComparison.Ordinal);
        Assert.Contains("350.50", text, StringComparison.Ordinal);
    }

    [Fact]
    public void BuildBuildingReport_MultipleRecords_SortedByApartmentAndCorrectSum()
    {
        // Arrange
        var (_, reportService, bills) = CreateSut();
        SeedIssuedBill(bills, 1, "SUB-001", 300m); // кв. 12
        SeedIssuedBill(bills, 2, "SUB-002", 150m); // кв. 3
        var cancelled = new UtilityBill(3, "SUB-001", NovDate);
        cancelled.AddLine(new BillLine("ELEC", "Електроенергія", 5m, 10m));
        cancelled.Cancel();
        bills.Add(cancelled);

        // Act
        BuildingChargesReport report = reportService.GenerateReport("10А", NovDate);

        // Assert
        Assert.Equal(2, report.Rows.Count);
        Assert.Equal(3, report.Rows[0].ApartmentNumber);
        Assert.Equal(12, report.Rows[1].ApartmentNumber);
        Assert.Equal(450m, report.GrandTotal);
    }
}
