using BasicGrpcService.Basic.Service.V1;
using Grpc.Core;
using Grpc.Health.V1;
using Grpc.Net.Client;
using BasicServiceClient = BasicGrpcService.Basic.V1.BasicService.BasicServiceClient;

namespace BasicGrpc.Service.IntegrationTests;

public sealed class BasicServiceTests(BasicServiceFactory factory) : IClassFixture<BasicServiceFactory>, IDisposable
{
    private readonly GrpcChannel _channel = factory.CreateChannel();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _channel.Dispose();

    [Fact]
    public async Task Hello_ReturnsGreetingCloudEvent()
    {
        var response = await new BasicServiceClient(_channel).HelloAsync(
            new HelloRequest { Message = "World" }, cancellationToken: Ct);

        Assert.Equal("/basic.v1.BasicService/Hello", response.CloudEvent.Source);
        Assert.Equal("1.0", response.CloudEvent.SpecVersion);
        Assert.Equal("Hello, World", response.CloudEvent.ProtoData.Unpack<HelloResponseEvent>().Greeting);
    }

    [Fact]
    public async Task Talk_RepliesToEachMessage()
    {
        using var call = new BasicServiceClient(_channel).Talk(cancellationToken: Ct);

        await call.RequestStream.WriteAsync(new TalkRequest { Message = "I am happy" }, Ct);
        Assert.True(await call.ResponseStream.MoveNext(Ct));
        Assert.Contains("happy", call.ResponseStream.Current.Answer, StringComparison.Ordinal);

        await call.RequestStream.WriteAsync(new TalkRequest { Message = "hello" }, Ct);
        Assert.True(await call.ResponseStream.MoveNext(Ct));
        Assert.False(string.IsNullOrWhiteSpace(call.ResponseStream.Current.Answer));

        await call.RequestStream.CompleteAsync();
        Assert.False(await call.ResponseStream.MoveNext(Ct));
    }

    [Fact]
    public async Task Background_StreamsProgressThenComplete()
    {
        using var call = new BasicServiceClient(_channel).Background(
            new BackgroundRequest { Processes = 5 }, cancellationToken: Ct);

        var events = new List<BackgroundResponseEvent>();
        await foreach (var response in call.ResponseStream.ReadAllAsync(Ct))
        {
            events.Add(response.CloudEvent.ProtoData.Unpack<BackgroundResponseEvent>());
        }

        Assert.Equal(6, events.Count);
        Assert.Equal(State.Complete, events[^1].State);
        Assert.Equal(5, events[^1].Responses.Count);
    }

    [Fact]
    public async Task Background_TooManyProcesses_IsInvalidArgument()
    {
        using var call = new BasicServiceClient(_channel).Background(
            new BackgroundRequest { Processes = 100_000 }, cancellationToken: Ct);

        var ex = await Assert.ThrowsAsync<RpcException>(() => call.ResponseStream.MoveNext(Ct));
        Assert.Equal(StatusCode.InvalidArgument, ex.StatusCode);
    }

    [Theory]
    [InlineData("")]
    [InlineData("basic.v1.BasicService")]
    public async Task Health_IsServing(string service)
    {
        var response = await new Health.HealthClient(_channel).CheckAsync(
            new HealthCheckRequest { Service = service }, cancellationToken: Ct);

        Assert.Equal(HealthCheckResponse.Types.ServingStatus.Serving, response.Status);
    }
}
