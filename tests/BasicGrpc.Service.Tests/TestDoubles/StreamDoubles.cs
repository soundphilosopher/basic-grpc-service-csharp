using Grpc.Core;

namespace BasicGrpc.Service.Tests.TestDoubles;

/// <summary>Collects everything written to a server stream.</summary>
public sealed class RecordingStreamWriter<T> : IServerStreamWriter<T> where T : class
{
    public List<T> Messages { get; } = [];

    public WriteOptions? WriteOptions { get; set; }

    public Task WriteAsync(T message)
    {
        Messages.Add(message);
        return Task.CompletedTask;
    }

    public Task WriteAsync(T message, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return WriteAsync(message);
    }
}

/// <summary>Replays a fixed list of messages as a client request stream.</summary>
public sealed class ListStreamReader<T>(IEnumerable<T> messages) : IAsyncStreamReader<T> where T : class
{
    private readonly IEnumerator<T> _enumerator = messages.GetEnumerator();

    public T Current => _enumerator.Current;

    public Task<bool> MoveNext(CancellationToken cancellationToken) => Task.FromResult(_enumerator.MoveNext());
}

/// <summary>Deterministic id generator: "id-1", "id-2", ...</summary>
public sealed class SequentialIdGenerator : BasicGrpc.Service.Common.CloudEvents.IIdGenerator
{
    private int _next;

    public string NewId() => "id-" + Interlocked.Increment(ref _next);
}
