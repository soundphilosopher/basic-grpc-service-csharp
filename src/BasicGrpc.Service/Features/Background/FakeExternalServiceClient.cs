using BasicGrpcService.Basic.Service.V1;

namespace BasicGrpc.Service.Features.Background;

/// <summary>
/// Simulated external service: waits a random 500–1400 ms and returns a stub response.
/// </summary>
/// <remarks>
/// The delay uses <see cref="Task.Delay(TimeSpan, TimeProvider, CancellationToken)"/>, which releases the
/// thread while waiting (essential for the concurrent fan-out) and honours both cancellation and an
/// injected <see cref="TimeProvider"/>. <see cref="Random.Shared"/> is thread-safe and avoids seed collisions.
/// </remarks>
public sealed class FakeExternalServiceClient(TimeProvider timeProvider) : IExternalServiceClient
{
    /// <inheritdoc />
    public async Task<SomeServiceResponse> CallAsync(string name, string type, CancellationToken cancellationToken)
    {
#pragma warning disable CA5394 // Random is fine for simulated latency; not security-sensitive.
        var delay = TimeSpan.FromMilliseconds(Random.Shared.Next(500, 1400));
#pragma warning restore CA5394
        await Task.Delay(delay, timeProvider, cancellationToken);

        return new SomeServiceResponse
        {
            Id = Guid.NewGuid().ToString(),
            Name = name,
            Version = "1.0",
            Data = new SomeServiceData { Type = type, Value = "some data" },
        };
    }
}
