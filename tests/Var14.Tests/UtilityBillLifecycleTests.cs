using System;
using Var14.Domain;
using Xunit;

namespace Var14.Tests;

public class UtilityBillLifecycleTests
{
    private static UtilityBill CreateDraftWithLine()
    {
        var bill = new UtilityBill(1, "SUB-001", new DateOnly(2026, 11, 20));
        bill.AddLine(new BillLine("ELEC", "Електроенергія", 50m, 4.32m));
        return bill;
    }

    [Fact]
    public void Issue_DraftWithLines_ChangesStatusToIssuedAndSetsTotal()
    {
        // Arrange
        var bill = CreateDraftWithLine();

        // Act
        bill.Issue(216.00m);

        // Assert
        Assert.Equal(UtilityBillStatus.Issued, bill.Status);
        Assert.Equal(216.00m, bill.TotalAmount);
    }

    [Fact]
    public void Issue_EmptyDraft_ThrowsDomainRuleException()
    {
        // Arrange
        var bill = new UtilityBill(1, "SUB-001", new DateOnly(2026, 11, 20));

        // Act & Assert
        var ex = Assert.Throws<DomainRuleException>(() => bill.Issue(0m));
        Assert.Equal("bill.empty", ex.Rule);
    }

    [Fact]
    public void Issue_AlreadyIssued_ThrowsDomainRuleException()
    {
        // Arrange
        var bill = CreateDraftWithLine();
        bill.Issue(216.00m);

        // Act & Assert
        var ex = Assert.Throws<DomainRuleException>(() => bill.Issue(216.00m));
        Assert.Equal("bill.issue", ex.Rule);
    }

    [Fact]
    public void AddLine_NonDraftBill_ThrowsDomainRuleException()
    {
        // Arrange
        var bill = CreateDraftWithLine();
        bill.Issue(216.00m);
        var extraLine = new BillLine("WATER", "Вода", 5m, 30m);

        // Act & Assert
        var ex = Assert.Throws<DomainRuleException>(() => bill.AddLine(extraLine));
        Assert.Equal("bill.add_line", ex.Rule);
    }

    [Fact]
    public void Pay_IssuedBill_ChangesStatusToPaid()
    {
        // Arrange
        var bill = CreateDraftWithLine();
        bill.Issue(216.00m);

        // Act
        bill.Pay();

        // Assert
        Assert.Equal(UtilityBillStatus.Paid, bill.Status);
    }

    [Fact]
    public void Pay_DraftBill_ThrowsDomainRuleException()
    {
        // Arrange
        var bill = CreateDraftWithLine();

        // Act & Assert
        var ex = Assert.Throws<DomainRuleException>(() => bill.Pay());
        Assert.Equal("bill.pay", ex.Rule);
    }

    [Fact]
    public void Cancel_IssuedBill_ChangesStatusToCancelledAndResetsTotal()
    {
        // Arrange
        var bill = CreateDraftWithLine();
        bill.Issue(216.00m);

        // Act
        bill.Cancel();

        // Assert
        Assert.Equal(UtilityBillStatus.Cancelled, bill.Status);
        Assert.Equal(0m, bill.TotalAmount);
    }

    [Fact]
    public void Cancel_PaidBill_ThrowsDomainRuleException()
    {
        // Arrange
        var bill = CreateDraftWithLine();
        bill.Issue(216.00m);
        bill.Pay();

        // Act & Assert
        var ex = Assert.Throws<DomainRuleException>(() => bill.Cancel());
        Assert.Equal("bill.cancel", ex.Rule);
    }

    [Fact]
    public void Archive_PaidBill_ChangesStatusToArchivedAndReturnsSnapshot()
    {
        // Arrange
        var bill = CreateDraftWithLine();
        bill.Issue(216.00m);
        bill.Pay();
        var archivedDate = new DateOnly(2026, 11, 29);

        // Act
        ArchivedUtilityBill archived = bill.Archive(archivedDate);

        // Assert
        Assert.Equal(UtilityBillStatus.Archived, bill.Status);
        Assert.Equal(1, archived.Id);
        Assert.Equal(216.00m, archived.TotalAmount);
        Assert.Equal(archivedDate, archived.ArchivedAt);
    }

    [Fact]
    public void Archive_IssuedBill_ThrowsDomainRuleException()
    {
        // Arrange
        var bill = CreateDraftWithLine();
        bill.Issue(216.00m);

        // Act & Assert
        var ex = Assert.Throws<DomainRuleException>(
            () => bill.Archive(new DateOnly(2026, 11, 29)));
        Assert.Equal("bill.archive", ex.Rule);
    }

    [Fact]
    public void Restore_SavedSnapshot_RestoresStatusAndLines()
    {
        // Arrange
        var lines = new[] { new BillLine("WATER", "Вода", 10m, 30m) };
        var snapshot = new BillStateSnapshot(UtilityBillStatus.Paid, 300m, lines);

        // Act
        var bill = UtilityBill.Restore(7, "SUB-007", new DateOnly(2026, 11, 1), snapshot);

        // Assert
        Assert.Equal(7, bill.Id);
        Assert.Equal(UtilityBillStatus.Paid, bill.Status);
        Assert.Equal(300m, bill.TotalAmount);
        Assert.Single(bill.Lines);
    }
}
