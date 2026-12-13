using System.ComponentModel.DataAnnotations;
using System.Threading.Channels;
using BasicGrpc.Service.Common.CloudEvents;
using BasicGrpcService.Basic.Service.V1;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using Microsoft.Extensions.Options;

namespace BasicGrpc.Service.Features.Background;

/// <summary>
/// Background feature (server streaming): runs <c>processes</c> external calls concurrently
/// and streams a cumulative status event as each one completes.
/// </summary>
/// <remarks>
/// <para>Uses a <b>fan-out/fan-in</b> pattern backed by a bounded <see cref="Channel{T}"/>:</para>
/// <list type="number">
///   <item><description>
///     <b>Fan-out</b> — all processes start concurrently. Each writes its
///     <see cref="SomeServiceResponse"/> (or <see langword="null"/> on failure/timeout) into the channel.
///   </description></item>
///   <item><description>
///     <b>Fan-in</b> — a single sequential loop drains the channel. Only this loop mutates the shared
///     <see cref="BackgroundResponseEvent"/>, so no locking is needed. The client observes the list grow
///     in completion order.
///   </description></item>
/// </list>
/// <para>
/// A final event is always sent: <see cref="State.Complete"/> if every call succeeded,
/// otherwise <see cref="State.CompleteWithError"/>.
/// </para>
/// <para>
/// Reliability guards: the number of processes is validated against
/// <see cref="BackgroundOptions.MaxProcesses"/>, the channel capacity is bounded by the number of
/// processes, and each call is limited by <see cref="BackgroundOptions.CallTimeout"/>.
/// Client cancellation is never swallowed, so a disconnect stops all processes.
/// </para>
/// </remarks>
public sealed class BackgroundHandler(
    IExternalServiceClient client,
    ICloudEventFactory cloudEvents,
    TimeProvider timeProvider,
    IOptions<BackgroundOptions> options)
{
    private static readonly string[] ServiceTypes = ["rpc", "grpc", "file", "rest", "mail", "graphql"];

    /// <summary>Executes the request and streams progress to <paramref name="responseStream"/>.</summary>
    /// <exception cref="ValidationException"><c>processes</c> is negative or above the configured maximum.</exception>
    public async Task HandleAsync(
        BackgroundRequest request,
        IServerStreamWriter<BackgroundResponse> responseStream,
        string source,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(responseStream);

        var processCount = Validate(request.Processes, options.Value.MaxProcesses);
        var callTimeout = options.Value.CallTimeout;

        var responseEvent = new BackgroundResponseEvent
        {
            State = State.Process,
            StartedAt = Timestamp.FromDateTimeOffset(timeProvider.GetUtcNow()),
        };

        // Every process writes exactly one item, so this capacity never blocks a writer.
        var channel = Channel.CreateBounded<SomeServiceResponse?>(Math.Max(1, processCount));

        // Fan-out.
        var processes = Enumerable
            .Range(0, processCount)
            .Select(i => RunProcessAsync(i, channel.Writer, callTimeout, cancellationToken))
            .ToList();

        _ = Task.WhenAll(processes).ContinueWith(
            t => channel.Writer.Complete(t.IsFaulted ? t.Exception : null),
            CancellationToken.None,
            TaskContinuationOptions.None,
            TaskScheduler.Default);

        var hasErrors = false;

        // Fan-in: sequential, so mutating responseEvent is safe without locks.
        await foreach (var result in channel.Reader.ReadAllAsync(cancellationToken))
        {
            if (result is null)
            {
                hasErrors = true;
                continue;
            }

            responseEvent.Responses.Add(result);
            await responseStream.WriteAsync(Wrap(responseEvent, source), cancellationToken);
        }

        responseEvent.State = hasErrors ? State.CompleteWithError : State.Complete;
        responseEvent.CompletedAt = Timestamp.FromDateTimeOffset(timeProvider.GetUtcNow());
        await responseStream.WriteAsync(Wrap(responseEvent, source), cancellationToken);
    }

    private static int Validate(long processes, int maxProcesses)
    {
        if (processes < 0 || processes > maxProcesses)
        {
            throw new ValidationException($"processes must be between 0 and {maxProcesses}, but was {processes}.");
        }

        return (int)processes;
    }

    private BackgroundResponse Wrap(BackgroundResponseEvent responseEvent, string source)
        => new() { CloudEvent = cloudEvents.Create(source, Any.Pack(responseEvent)) };

    /// <summary>
    /// Runs one external call. Failures and timeouts are reported as <see langword="null"/> so the other
    /// processes keep running; cancellation of the whole call is intentionally not caught.
    /// </summary>
    private async Task RunProcessAsync(
        int index,
        ChannelWriter<SomeServiceResponse?> writer,
        TimeSpan callTimeout,
        CancellationToken cancellationToken)
    {
        SomeServiceResponse? result;

        using (var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            timeout.CancelAfter(callTimeout);
            try
            {
                result = await client.CallAsync("service-" + index, ServiceTypes[index % ServiceTypes.Length], timeout.Token);
            }
#pragma warning disable CA1031 // Any failure of a single process is recorded, not propagated.
            catch (Exception) when (!cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031
            {
                result = null;
            }
        }

        await writer.WriteAsync(result, cancellationToken);
    }
}

/// <summary>DI registration for the Background feature.</summary>
public static class BackgroundFeature
{
    /// <summary>Registers <see cref="BackgroundHandler"/>, its options (validated on start) and the external client.</summary>
    public static IServiceCollection AddBackgroundFeature(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<BackgroundOptions>()
            .Bind(configuration.GetSection(BackgroundOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton<IExternalServiceClient, FakeExternalServiceClient>();
        services.AddSingleton<BackgroundHandler>();
        return services;
    }
}
