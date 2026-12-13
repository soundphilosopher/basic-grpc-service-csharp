using System.ComponentModel.DataAnnotations;
using BasicGrpc.Service.Common.CloudEvents;
using BasicGrpc.Service.Features.Background;
using BasicGrpc.Service.Tests.TestDoubles;
using BasicGrpcService.Basic.Service.V1;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace BasicGrpc.Service.Tests.Features;

public class BackgroundHandlerTests
{
    private const string Source = "/basic.v1.BasicService/Background";

    /// <summary>External client whose behaviour per service name is scripted by the test.</summary>
    private sealed class ScriptedClient(Func<string, CancellationToken, Task>? behaviour = null) : IExternalServiceClient
    {
        public async Task<SomeServiceResponse> CallAsync(string name, string type, CancellationToken cancellationToken)
        {
            if (behaviour is not null)
            {
                await behaviour(name, cancellationToken);
            }

            return new SomeServiceResponse { Id = name, Name = name, Version = "1.0", Data = new SomeServiceData { Type = type } };
        }
    }

    private static BackgroundHandler CreateHandler(IExternalServiceClient client, BackgroundOptions? options = null)
        => new(
            client,
            new CloudEventFactory(new FakeTimeProvider(), new SequentialIdGenerator()),
            new FakeTimeProvider(),
            Options.Create(options ?? new BackgroundOptions()));

    private static List<BackgroundResponseEvent> Events(RecordingStreamWriter<BackgroundResponse> writer)
        => writer.Messages.Select(m => m.CloudEvent.ProtoData.Unpack<BackgroundResponseEvent>()).ToList();

    [Fact]
    public async Task AllSucceed_StreamsGrowingListThenComplete()
    {
        var writer = new RecordingStreamWriter<BackgroundResponse>();

        await CreateHandler(new ScriptedClient()).HandleAsync(
            new BackgroundRequest { Processes = 3 }, writer, Source, TestContext.Current.CancellationToken);

        var events = Events(writer);
        Assert.Equal(4, events.Count);
        Assert.Equal([1, 2, 3, 3], events.Select(e => e.Responses.Count));
        Assert.All(events.Take(3), e => Assert.Equal(State.Process, e.State));
        Assert.Equal(State.Complete, events[^1].State);
        Assert.NotNull(events[^1].CompletedAt);
        Assert.All(writer.Messages, m => Assert.Equal(Source, m.CloudEvent.Source));
    }

    [Fact]
    public async Task OneFails_FinalStateIsCompleteWithError()
    {
        var client = new ScriptedClient((name, _) =>
            name == "service-1" ? throw new InvalidOperationException("boom") : Task.CompletedTask);
        var writer = new RecordingStreamWriter<BackgroundResponse>();

        await CreateHandler(client).HandleAsync(
            new BackgroundRequest { Processes = 3 }, writer, Source, TestContext.Current.CancellationToken);

        var final = Events(writer)[^1];
        Assert.Equal(State.CompleteWithError, final.State);
        Assert.Equal(2, final.Responses.Count);
        Assert.DoesNotContain(final.Responses, r => r.Name == "service-1");
    }

    [Fact]
    public async Task CallExceedingTimeout_IsRecordedAsFailure()
    {
        var client = new ScriptedClient((name, ct) =>
            name == "service-0" ? Task.Delay(Timeout.Infinite, ct) : Task.CompletedTask);
        var writer = new RecordingStreamWriter<BackgroundResponse>();
        var options = new BackgroundOptions { CallTimeout = TimeSpan.FromMilliseconds(50) };

        await CreateHandler(client, options).HandleAsync(
            new BackgroundRequest { Processes = 2 }, writer, Source, TestContext.Current.CancellationToken);

        var final = Events(writer)[^1];
        Assert.Equal(State.CompleteWithError, final.State);
        Assert.Equal("service-1", Assert.Single(final.Responses).Name);
    }

    [Fact]
    public async Task ZeroProcesses_SendsSingleCompleteEvent()
    {
        var writer = new RecordingStreamWriter<BackgroundResponse>();

        await CreateHandler(new ScriptedClient()).HandleAsync(
            new BackgroundRequest { Processes = 0 }, writer, Source, TestContext.Current.CancellationToken);

        Assert.Equal(State.Complete, Assert.Single(Events(writer)).State);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(11)]
    public async Task ProcessesOutOfRange_ThrowsValidationException(long processes)
    {
        var handler = CreateHandler(new ScriptedClient(), new BackgroundOptions { MaxProcesses = 10 });

        await Assert.ThrowsAsync<ValidationException>(() => handler.HandleAsync(
            new BackgroundRequest { Processes = processes },
            new RecordingStreamWriter<BackgroundResponse>(),
            Source,
            TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ClientCancellation_PropagatesAndIsNotSwallowed()
    {
        using var cts = new CancellationTokenSource();
        var client = new ScriptedClient((_, ct) => Task.Delay(Timeout.Infinite, ct));
        var task = CreateHandler(client).HandleAsync(
            new BackgroundRequest { Processes = 2 }, new RecordingStreamWriter<BackgroundResponse>(), Source, cts.Token);

        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }
}
