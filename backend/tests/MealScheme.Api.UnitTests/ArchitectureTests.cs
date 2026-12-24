using System.Reflection;

namespace MealScheme.Api.UnitTests;

[Trait("Requirement", "ARC-1")]
public class ArchitectureTests
{
    #region Domain

    [Fact]
    public void DomainAssembly_WhenCompiled_ReferencesNoOtherLayer()
    {
        // Act
        var layers = GetReferencedLayers("MealScheme.Domain");

        // Assert
        Assert.Empty(layers);
    }

    #endregion

    #region Application

    [Fact]
    public void ApplicationAssembly_WhenCompiled_ReferencesNoLayerExceptDomain()
    {
        // Act
        var layers = GetReferencedLayers("MealScheme.Application");

        // Assert
        Assert.DoesNotContain(layers, layer => layer != "MealScheme.Domain");
    }

    #endregion

    #region Infrastructure

    [Fact]
    public void InfrastructureAssembly_WhenCompiled_DoesNotReferenceApi()
    {
        // Act
        var layers = GetReferencedLayers("MealScheme.Infrastructure");

        // Assert
        Assert.DoesNotContain("MealScheme.Api", layers);
    }

    #endregion

    private static string[] GetReferencedLayers(string assembly) =>
        [.. Assembly.Load(assembly).GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => name.StartsWith("MealScheme.", StringComparison.Ordinal))];
}
