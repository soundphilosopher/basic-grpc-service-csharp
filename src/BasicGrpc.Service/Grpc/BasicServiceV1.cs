using BasicGrpc.Service.Features.Background;
using BasicGrpc.Service.Features.Hello;
using BasicGrpc.Service.Features.Talk;
using BasicGrpcService.Basic.Service.V1;
using Grpc.Core;

namespace BasicGrpc.Service.Grpc;

/// <summary>
/// gRPC transport for <c>basic.v1.BasicService</c>. Deliberately thin: each RPC delegates to its
/// feature handler under <c>Features/</c>, which owns the actual behaviour.
/// </summary>
/// <remarks>
/// <list type="bullet">
///   <item><description><see cref="Hello"/> — unary → <see cref="HelloHandler"/>.</description></item>
///   <item><description><see cref="Talk"/> — bidirectional streaming → <see cref="TalkHandler"/>.</description></item>
///   <item><description><see cref="Background"/> — server streaming (fan-out/fan-in) → <see cref="BackgroundHandler"/>.</description></item>
/// </list>
/// Exceptions are translated to gRPC status codes by <c>Common.Grpc.ExceptionInterceptor</c>.
/// </remarks>
public sealed class BasicServiceV1(
    HelloHandler hello,
    TalkHandler talk,
    BackgroundHandler background) : BasicGrpcService.Basic.V1.BasicService.BasicServiceBase
{
    /// <inheritdoc />
    public override Task<HelloResponse> Hello(HelloRequest request, ServerCallContext context)
        => Task.FromResult(hello.Handle(request, context.Method));

    /// <inheritdoc />
    public override Task Talk(
        IAsyncStreamReader<TalkRequest> requestStream,
        IServerStreamWriter<TalkResponse> responseStream,
        ServerCallContext context)
        => talk.HandleAsync(requestStream, responseStream, context.CancellationToken);

    /// <inheritdoc />
    public override Task Background(
        BackgroundRequest request,
        IServerStreamWriter<BackgroundResponse> responseStream,
        ServerCallContext context)
        => background.HandleAsync(request, responseStream, context.Method, context.CancellationToken);
}
