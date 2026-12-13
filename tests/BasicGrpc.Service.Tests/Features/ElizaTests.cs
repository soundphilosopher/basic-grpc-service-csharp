using BasicGrpc.Service.Features.Talk;

namespace BasicGrpc.Service.Tests.Features;

public class ElizaTests
{
    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Reply_EmptyInput_AsksToGoOn(string input)
        => Assert.Equal("Please go on.", new Eliza().Reply(input));

    [Fact]
    public void Reply_IAm_ReflectsCapturedPhrase()
        => Assert.Contains("tired", new Eliza().Reply("I am tired."), StringComparison.Ordinal);

    [Fact]
    public void Reply_RepeatedInput_CyclesThroughResponses()
    {
        var eliza = new Eliza();

        var first = eliza.Reply("hello");
        var second = eliza.Reply("hello");

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void Reply_AnyInput_IsNeverEmpty()
        => Assert.False(string.IsNullOrWhiteSpace(new Eliza().Reply("xyzzy plugh")));
}
