using FluentAssertions;
using Mnestix.AasGenerator.Interface;

namespace Interface.Consumer.Tests;

public class InterfaceConsumerTests
{
    [Test]
    public void Package_ExposesFacadeWithoutImplementationOrWebDependencies()
    {
        var facadeType = typeof(IAasGeneratorClient);
        var referencedAssemblies = facadeType.Assembly
            .GetReferencedAssemblies()
            .Select(assembly => assembly.Name)
            .ToArray();

        facadeType.GetMethods().Should().HaveCount(14);
        referencedAssemblies.Should().NotContain("MnestixCore");
        referencedAssemblies.Should().NotContain(name =>
            name != null && name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }
}
