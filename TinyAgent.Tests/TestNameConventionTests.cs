using System.Reflection;
using Xunit;

namespace TinyAgent.Tests;

public class TestNameConventionTests
{
    [Fact]
    public void All_Test_Method_Names_When_Validated_Should_Follow_Naming_Convention()
    {
        MethodInfo[] testMethods = [.. Assembly.GetExecutingAssembly()
            .GetTypes()
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(method => method.GetCustomAttributes(typeof(FactAttribute), inherit: false).Length != 0 || method.GetCustomAttributes(typeof(TheoryAttribute), inherit: false).Length != 0)];

        Assert.NotEmpty(testMethods);

        foreach (MethodInfo method in testMethods)
        {
            Assert.Matches(@"^[A-Za-z0-9_]+_When_.+_Should_.+$", method.Name);
        }
    }
}
