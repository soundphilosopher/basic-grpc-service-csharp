using BasicGrpc.Service.Common.CloudEvents;
using BasicGrpcService.Basic.Service.V1;
using Google.Protobuf.WellKnownTypes;

namespace BasicGrpc.Service.Features.Hello;

/// <summary>
/// Hello feature (unary): returns a personalised greeting wrapped in a CloudEvent.
/// </summary>
public sealed class HelloHandler(ICloudEventFactory cloudEvents)
{
    /// <summary>Builds the greeting response for <paramref name="request"/>.</summary>
    /// <param name="request">The incoming request containing the name/message to greet.</param>
    /// <param name="source">The CloudEvent source (the gRPC method path).</param>
    /// <returns>
    /// A <see cref="HelloResponse"/> whose CloudEvent payload is a packed <see cref="HelloResponseEvent"/>.
    /// </returns>
    public HelloResponse Handle(HelloRequest request, string source)
    {
        ArgumentNullException.ThrowIfNull(request);

        var payload = Any.Pack(new HelloResponseEvent { Greeting = "Hello, " + request.Message });
        return new HelloResponse { CloudEvent = cloudEvents.Create(source, payload) };
    }
}

/// <summary>DI registration for the Hello feature.</summary>
public static class HelloFeature
{
    /// <summary>Registers <see cref="HelloHandler"/>.</summary>
    public static IServiceCollection AddHelloFeature(this IServiceCollection services)
        => services.AddSingleton<HelloHandler>();
}
