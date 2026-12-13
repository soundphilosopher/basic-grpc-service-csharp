using BasicGrpc.Service.Common.CloudEvents;
using BasicGrpc.Service.Features.Hello;
using BasicGrpc.Service.Tests.TestDoubles;
using BasicGrpcService.Basic.Service.V1;
using Microsoft.Extensions.Time.Testing;

namespace BasicGrpc.Service.Tests.Features;

public class HelloHandlerTests
{
    [Fact]
    public void Handle_ReturnsGreetingInCloudEvent()
    {
        var handler = new HelloHandler(new CloudEventFactory(new FakeTimeProvider(), new SequentialIdGenerator()));

        var response = handler.Handle(new HelloRequest { Message = "World" }, "/basic.v1.BasicService/Hello");

        Assert.Equal("/basic.v1.BasicService/Hello", response.CloudEvent.Source);
        Assert.Equal("Hello, World", response.CloudEvent.ProtoData.Unpack<HelloResponseEvent>().Greeting);
    }
}
