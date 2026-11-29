using System;
using System.Globalization;
using Var14.Application.Pricing;
using Var14.Domain;
using Xunit;

namespace Var14.Tests;

public class TieredPrivilegePricingPolicyTests
{
    private readonly TieredPrivilegePricingPolicy _policy = new();

    [Theory]
    [InlineData("50", "10", PrivilegeCategory.None, "500.00")]
    [InlineData("50", "10", PrivilegeCategory.Privileged, "375.00")]
    [InlineData("50", "10", PrivilegeCategory.Subsidy, "250.00")]
    [InlineData("100", "10", PrivilegeCategory.None, "1000.00")]
    [InlineData("120", "10", PrivilegeCategory.None, "1300.00")]
    [InlineData("120", "10", PrivilegeCategory.Privileged, "975.00")]
    [InlineData("120", "10", PrivilegeCategory.Subsidy, "650.00")]
    [InlineData("0", "10", PrivilegeCategory.Subsidy, "0.00")]
    [InlineData("50", "0", PrivilegeCategory.Privileged, "0.00")]
    public void CalculateLineAmount_DecisionTableAndBoundaries_ReturnsExpectedAmount(
        string volumeStr,
        string tariffStr,
        PrivilegeCategory privilege,
        string expectedStr)
    {
        // Arrange
        decimal volume = decimal.Parse(volumeStr, CultureInfo.InvariantCulture);
        decimal tariff = decimal.Parse(tariffStr, CultureInfo.InvariantCulture);
        decimal expected = decimal.Parse(expectedStr, CultureInfo.InvariantCulture);
        var line = new BillLine("ELEC", "Електроенергія", volume, tariff);

        // Act
        decimal actual = _policy.CalculateLineAmount(line, privilege);

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void CalculateLineAmount_DiscountExceedsMaxCap_CapsDiscountAt2000()
    {
        // Arrange
        var line = new BillLine("HEAT", "Опалення", 500m, 10m);

        // Act
        decimal actual = _policy.CalculateLineAmount(line, PrivilegeCategory.Subsidy);

        // Assert
        Assert.Equal(5000.00m, actual);
    }

    [Fact]
    public void CalculateLineAmount_HalfCentResult_RoundsAwayFromZero()
    {
        // Arrange
        var line = new BillLine("ELEC", "Електроенергія", 1m, 10.01m);

        // Act
        decimal actual = _policy.CalculateLineAmount(line, PrivilegeCategory.Subsidy);

        // Assert
        Assert.Equal(5.01m, actual);
    }

    [Fact]
    public void CalculateLineAmount_NullLine_ThrowsArgumentNullException()
    {
        // Act & Assert
        Assert.Throws<ArgumentNullException>(
            () => _policy.CalculateLineAmount(null!, PrivilegeCategory.None));
    }
}
