using System.Reflection;
using BasicGrpc.Service.Features.Hello;
using NetArchTest.Rules;

namespace BasicGrpc.ArchitectureTests;

/// <summary>
/// Guards the vertical-slice structure:
/// <list type="bullet">
///   <item><description>Slices are independent — a feature never references another feature.</description></item>
///   <item><description>Features and Common never reference the gRPC transport layer (<c>Grpc/</c>).</description></item>
///   <item><description>Common never references Features.</description></item>
///   <item><description>Contracts (generated code) never references the service.</description></item>
/// </list>
/// </summary>
public class VerticalSliceRulesTests
{
    private const string Root = "BasicGrpc.Service";
    private const string FeaturesNs = Root + ".Features";

    private static readonly Assembly ServiceAssembly = typeof(HelloHandler).Assembly;
    private static readonly Assembly ContractsAssembly = typeof(BasicGrpcService.Basic.V1.BasicService).Assembly;

    public static TheoryData<string> Features => new(
        ServiceAssembly.GetTypes()
            .Select(t => t.Namespace)
            .OfType<string>()
            .Where(ns => ns.StartsWith(FeaturesNs + ".", StringComparison.Ordinal))
            .Distinct());

    [Theory]
    [MemberData(nameof(Features))]
    public void Feature_DoesNotDependOnOtherFeatures(string feature)
    {
        var others = Features.Select(f => (string)f.Data).Where(f => f != feature).ToArray();

        var result = Types.InAssembly(ServiceAssembly)
            .That().ResideInNamespace(feature)
            .ShouldNot().HaveDependencyOnAny(others)
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Theory]
    [InlineData(FeaturesNs)]
    [InlineData(Root + ".Common")]
    public void FeaturesAndCommon_DoNotDependOnTransport(string ns)
    {
        var result = Types.InAssembly(ServiceAssembly)
            .That().ResideInNamespace(ns)
            .ShouldNot().HaveDependencyOn(Root + ".Grpc")
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Fact]
    public void Common_DoesNotDependOnFeatures()
    {
        var result = Types.InAssembly(ServiceAssembly)
            .That().ResideInNamespace(Root + ".Common")
            .ShouldNot().HaveDependencyOn(FeaturesNs)
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    [Fact]
    public void Contracts_DoNotDependOnService()
    {
        var result = Types.InAssembly(ContractsAssembly)
            .ShouldNot().HaveDependencyOn(Root)
            .GetResult();

        Assert.True(result.IsSuccessful, Describe(result));
    }

    private static string Describe(NetArchTest.Rules.TestResult result)
        => "Violating types: " + string.Join(", ", result.FailingTypeNames ?? []);
}
