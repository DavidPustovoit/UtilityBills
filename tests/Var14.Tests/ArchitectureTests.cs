using System.Linq;
using Var14.Application.Services;
using Var14.Domain;
using Xunit;

namespace Var14.Tests;

public class ArchitectureTests
{
    [Fact]
    public void Domain_ReferencedAssemblies_DoNotDependOnOuterLayers()
    {
        // Arrange
        var domainAssembly = typeof(UtilityBill).Assembly;

        // Act
        var forbidden = domainAssembly.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(name => name.Contains("Application", System.StringComparison.Ordinal)
                || name.Contains("Infrastructure", System.StringComparison.Ordinal)
                || name.Contains("Var14.App", System.StringComparison.Ordinal));

        // Assert
        Assert.Empty(forbidden);
    }

    [Fact]
    public void Application_ReferencedAssemblies_DoNotDependOnInfrastructureOrConsole()
    {
        // Arrange
        var appLayerAssembly = typeof(UtilityBillService).Assembly;

        // Act
        var forbidden = appLayerAssembly.GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(name => name.Contains("Infrastructure", System.StringComparison.Ordinal)
                || name.Contains("Var14.App", System.StringComparison.Ordinal));

        // Assert
        Assert.Empty(forbidden);
    }
}
