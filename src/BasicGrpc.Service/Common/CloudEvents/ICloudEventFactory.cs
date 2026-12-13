using BasicGrpcService.CloudEvents.V1;
using Google.Protobuf.WellKnownTypes;

namespace BasicGrpc.Service.Common.CloudEvents;

/// <summary>
/// Builds <see cref="CloudEvent"/> envelopes (CloudEvents specification v1.0) around protobuf payloads.
/// </summary>
public interface ICloudEventFactory
{
    /// <summary>
    /// Wraps <paramref name="protoData"/> in a fully populated <see cref="CloudEvent"/>.
    /// </summary>
    /// <param name="source">
    /// Event <c>source</c>; by convention the fully-qualified gRPC method path
    /// (e.g. <c>/basic.v1.BasicService/Hello</c>).
    /// </param>
    /// <param name="protoData">A message packed via <see cref="Any.Pack(Google.Protobuf.IMessage)"/>.</param>
    CloudEvent Create(string source, Any protoData);
}
