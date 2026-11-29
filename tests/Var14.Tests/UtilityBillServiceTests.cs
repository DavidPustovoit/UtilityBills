using System;
using Var14.Application.Pricing;
using Var14.Application.Services;
using Var14.Domain;
using Xunit;

namespace Var14.Tests;

public class UtilityBillServiceTests
{
    private static readonly DateOnly FixedDate = new(2026, 11, 29);

    private static (
        UtilityBillService Service,
        FakeUtilityBillRepository Bills,
        RecordingAppLogger Logger) CreateSut()
    {
        var bills = new FakeUtilityBillRepository();
        var subscribers = new FakeSubscriberRepository();
        subscribers.Seed(new Subscriber("SUB-001", "Абонент 1", new Address("10А", 1), PrivilegeCategory.None));
        subscribers.Seed(new Subscriber("SUB-002", "Абонент 2", new Address("10А", 2), PrivilegeCategory.Privileged));

        var tariffs = new FakeTariffCatalog();
        tariffs.Seed(new ServiceTariff("ELEC", "Електроенергія", "кВт·год", 10m));

        var clock = new FixedClock(FixedDate);
        var logger = new RecordingAppLogger();
        var service = new UtilityBillService(
            bills,
            subscribers,
            tariffs,
            new TieredPrivilegePricingPolicy(),
            clock,
            logger);

        return (service, bills, logger);
    }

    [Fact]
    public void RecordMeterReading_ValidReadings_AddsBillLineToDraft()
    {
        // Arrange
        var (service, bills, logger) = CreateSut();
        var reading = new MeterReading("ELEC", 100m, 150m, FixedDate);

        // Act
        var result = service.RecordMeterReading("SUB-001", reading);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(1, bills.AddCalls);
        Assert.Equal(1, bills.SaveCalls);
        Assert.Single(result.Value!.Lines);
        Assert.Equal(50m, result.Value.Lines[0].Volume);
        Assert.Contains(logger.Entries, e => e.Level == "Information" && e.Scenario == "UC-01");
    }

    [Fact]
    public void RecordMeterReading_UnknownSubscriber_ReturnsFailureAndLogsWarning()
    {
        // Arrange
        var (service, _, logger) = CreateSut();
        var reading = new MeterReading("ELEC", 10m, 20m, FixedDate);

        // Act
        var result = service.RecordMeterReading("SUB-999", reading);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.Contains(logger.Entries, e => e.Level == "Warning" && e.Scenario == "UC-01");
    }

    [Fact]
    public void RecordMeterReading_UnknownTariff_ReturnsFailure()
    {
        // Arrange
        var (service, _, _) = CreateSut();
        var reading = new MeterReading("UNKNOWN", 10m, 20m, FixedDate);

        // Act
        var result = service.RecordMeterReading("SUB-001", reading);

        // Assert
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void RecordMeterReading_NonDraftBill_ThrowsDomainRuleException()
    {
        // Arrange
        var (service, _, _) = CreateSut();
        var reading = new MeterReading("ELEC", 10m, 20m, FixedDate);
        var draft = service.RecordMeterReading("SUB-001", reading).Value!;
        service.IssueAndCalculateBill(draft.Id);

        // Act & Assert
        Assert.Throws<DomainRuleException>(
            () => service.RecordMeterReadingForBill(draft.Id, reading));
    }

    [Fact]
    public void IssueAndCalculateBill_ValidDraft_SetsIssuedAndAppliesPolicy()
    {
        // Arrange
        var (service, bills, _) = CreateSut();
        var reading = new MeterReading("ELEC", 0m, 120m, FixedDate);
        var draft = service.RecordMeterReading("SUB-002", reading).Value!;

        // Act
        var result = service.IssueAndCalculateBill(draft.Id);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(UtilityBillStatus.Issued, result.Value!.Status);
        Assert.Equal(975.00m, result.Value.TotalAmount);
        Assert.Equal(2, bills.SaveCalls);
    }

    [Fact]
    public void IssueAndCalculateBill_EmptyDraft_ThrowsDomainRuleException()
    {
        // Arrange
        var (service, bills, _) = CreateSut();
        bills.Add(new UtilityBill(10, "SUB-001", FixedDate));

        // Act & Assert
        var ex = Assert.Throws<DomainRuleException>(() => service.IssueAndCalculateBill(10));
        Assert.Equal("bill.empty", ex.Rule);
    }

    [Fact]
    public void IssueAndCalculateBill_AlreadyIssued_ThrowsDomainRuleException()
    {
        // Arrange
        var (service, _, _) = CreateSut();
        var reading = new MeterReading("ELEC", 0m, 50m, FixedDate);
        var bill = service.RecordMeterReading("SUB-001", reading).Value!;
        service.IssueAndCalculateBill(bill.Id);

        // Act & Assert
        Assert.Throws<DomainRuleException>(() => service.IssueAndCalculateBill(bill.Id));
    }

    [Fact]
    public void PayBill_IssuedBill_ChangesStatusToPaid()
    {
        // Arrange
        var (service, _, _) = CreateSut();
        var reading = new MeterReading("ELEC", 0m, 50m, FixedDate);
        var bill = service.RecordMeterReading("SUB-001", reading).Value!;
        service.IssueAndCalculateBill(bill.Id);

        // Act
        var result = service.PayBill(bill.Id);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(UtilityBillStatus.Paid, result.Value!.Status);
    }

    [Fact]
    public void ArchiveBill_PaidBill_UsesClockDateAndChangesStatusToArchived()
    {
        // Arrange
        var (service, _, _) = CreateSut();
        var reading = new MeterReading("ELEC", 0m, 50m, FixedDate);
        var bill = service.RecordMeterReading("SUB-001", reading).Value!;
        service.IssueAndCalculateBill(bill.Id);
        service.PayBill(bill.Id);

        // Act
        var result = service.ArchiveBill(bill.Id);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(FixedDate, result.Value!.ArchivedAt);
        Assert.Equal(UtilityBillStatus.Archived, result.Value.Status);
    }
}
