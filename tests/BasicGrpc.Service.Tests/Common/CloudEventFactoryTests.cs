using BasicGrpc.Service.Common.CloudEvents;
using BasicGrpc.Service.Tests.TestDoubles;
using BasicGrpcService.Basic.Service.V1;
using Google.Protobuf.WellKnownTypes;
using Microsoft.Extensions.Time.Testing;

namespace BasicGrpc.Service.Tests.Common;

public class CloudEventFactoryTests
{
    [Fact]
    public void Create_PopulatesAllCloudEventFields()
    {
        var now = new DateTimeOffset(2026, 1, 2, 3, 4, 5, TimeSpan.Zero);
        var factory = new CloudEventFactory(new FakeTimeProvider(now), new SequentialIdGenerator());
        var payload = Any.Pack(new HelloResponseEvent { Greeting = "Hello, World" });

        var ce = factory.Create("/basic.v1.BasicService/Hello", payload);

        Assert.Equal("id-1", ce.Id);
        Assert.Equal("1.0", ce.SpecVersion);
        Assert.Equal("type.googleapis.com/basic.service.v1.HelloResponseEvent", ce.Type);
        Assert.Equal("/basic.v1.BasicService/Hello", ce.Source);
        Assert.Equal("Hello, World", ce.ProtoData.Unpack<HelloResponseEvent>().Greeting);
        Assert.Equal(now, ce.Attributes["time"].CeTimestamp.ToDateTimeOffset());
    }

    [Fact]
    public void Create_GeneratesUniqueIdPerEvent()
    {
        var factory = new CloudEventFactory(new FakeTimeProvider(), new SequentialIdGenerator());
        var payload = Any.Pack(new HelloResponseEvent());

        Assert.NotEqual(factory.Create("s", payload).Id, factory.Create("s", payload).Id);
    }
}
