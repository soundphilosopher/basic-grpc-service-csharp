using BasicGrpc.Service.Features.Talk;
using BasicGrpc.Service.Tests.TestDoubles;
using BasicGrpcService.Basic.Service.V1;

namespace BasicGrpc.Service.Tests.Features;

public class TalkHandlerTests
{
    [Fact]
    public async Task HandleAsync_RepliesOncePerMessage()
    {
        var requests = new ListStreamReader<TalkRequest>(
        [
            new TalkRequest { Message = "hello" },
            new TalkRequest { Message = "I am sad" },
        ]);
        var responses = new RecordingStreamWriter<TalkResponse>();

        await new TalkHandler().HandleAsync(requests, responses, TestContext.Current.CancellationToken);

        Assert.Equal(2, responses.Messages.Count);
        Assert.Contains("sad", responses.Messages[1].Answer, StringComparison.Ordinal);
    }
}
