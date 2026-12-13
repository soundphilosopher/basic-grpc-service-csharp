using BasicGrpcService.CloudEvents.V1;
using Google.Protobuf.WellKnownTypes;

namespace BasicGrpc.Service.Common.CloudEvents;

/// <summary>
/// Default <see cref="ICloudEventFactory"/>.
/// </summary>
/// <remarks>
/// The following fields are populated:
/// <list type="table">
///   <listheader><term>Field</term><description>Value</description></listheader>
///   <item><term><c>id</c></term><description>A fresh id from <see cref="IIdGenerator"/> — unique per event.</description></item>
///   <item><term><c>specversion</c></term><description>Hardcoded to <c>"1.0"</c>.</description></item>
///   <item>
///     <term><c>type</c></term>
///     <description>
///       The <see cref="Any.TypeUrl"/> of the payload
///       (e.g. <c>type.googleapis.com/basic.service.v1.HelloResponseEvent</c>).
///     </description>
///   </item>
///   <item><term><c>source</c></term><description>The caller-supplied source, usually the gRPC method path.</description></item>
///   <item><term><c>data</c></term><description>The packed payload.</description></item>
///   <item><term><c>time</c></term><description>Current UTC time from <see cref="TimeProvider"/>, as a <c>ce_timestamp</c> attribute.</description></item>
/// </list>
/// Time and ids are injected so the output is fully deterministic under test.
/// </remarks>
public sealed class CloudEventFactory(TimeProvider timeProvider, IIdGenerator idGenerator) : ICloudEventFactory
{
    /// <summary>The CloudEvents specification version this factory emits.</summary>
    public const string SpecVersion = "1.0";

    /// <inheritdoc />
    public CloudEvent Create(string source, Any protoData)
    {
        ArgumentNullException.ThrowIfNull(protoData);

        var cloudEvent = new CloudEvent
        {
            Id = idGenerator.NewId(),
            SpecVersion = SpecVersion,
            Type = protoData.TypeUrl,
            Source = source,
            ProtoData = protoData,
        };
        cloudEvent.Attributes["time"] = new CloudEvent.Types.CloudEventAttributeValue
        {
            CeTimestamp = Timestamp.FromDateTimeOffset(timeProvider.GetUtcNow()),
        };
        return cloudEvent;
    }
}
