using System;
using Var14.Application.Validation;
using Var14.Domain;
using Xunit;

namespace Var14.Tests;

public class InputBarricadeTests
{
    private static readonly DateOnly SampleDate = new(2026, 11, 29);

    [Theory]
    [InlineData(null, "10", "20")]
    [InlineData("", "10", "20")]
    [InlineData("   ", "10", "20")]
    [InlineData("ELEC", "", "20")]
    [InlineData("ELEC", "abc", "20")]
    [InlineData("ELEC", "-1", "20")]
    [InlineData("ELEC", "1000001", "20")]
    [InlineData("ELEC", "10", "")]
    [InlineData("ELEC", "10", "abc")]
    [InlineData("ELEC", "10", "-5")]
    [InlineData("ELEC", "25", "20")]
    public void ParseMeterReading_InvalidInput_ReturnsFailure(
        string? serviceCode,
        string previousStr,
        string currentStr)
    {
        // Act
        var result = InputBarricade.ParseMeterReading(
            serviceCode,
            previousStr,
            currentStr,
            SampleDate);

        // Assert
        Assert.False(result.IsSuccess);
        Assert.False(string.IsNullOrWhiteSpace(result.Error));
    }

    [Fact]
    public void ParseMeterReading_ValidCommaDecimals_ReturnsReadingWithVolume()
    {
        // Act
        var result = InputBarricade.ParseMeterReading(" elec ", "100,5", "115,5", SampleDate);

        // Assert
        Assert.True(result.IsSuccess);
        Assert.NotNull(result.Value);
        Assert.Equal("ELEC", result.Value!.ServiceCode);
        Assert.Equal(15.0m, result.Value.ConsumedVolume);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("0")]
    [InlineData("-12")]
    [InlineData("abc")]
    public void ParseBillId_InvalidValue_ReturnsFailure(string? raw)
    {
        // Act
        var result = InputBarricade.ParseBillId(raw);

        // Assert
        Assert.False(result.IsSuccess);
    }

    [Theory]
    [InlineData("2026-13")]
    [InlineData("29.11.2026")]
    [InlineData("")]
    public void ParseBillingMonth_InvalidFormat_ReturnsFailure(string raw)
    {
        // Act
        var result = InputBarricade.ParseBillingMonth(raw);

        // Assert
        Assert.False(result.IsSuccess);
    }

    [Fact]
    public void ParseBillStatus_ValidIgnoreCase_ReturnsStatus()
    {
        // Act
        var result = InputBarricade.ParseBillStatus("issued");

        // Assert
        Assert.True(result.IsSuccess);
        Assert.Equal(UtilityBillStatus.Issued, result.Value);
    }
}
