using Var14.Application;
using Xunit;

namespace Var14.Tests;

public class VersionInfoTests
{
    [Fact]
    public void Current_AssemblyVersion_ReturnsVersionFromBuildProps()
    {
        // Arrange & Act
        string actual = VersionInfo.Current();

        // Assert
        Assert.Equal("1.0.0", actual);
    }
}
