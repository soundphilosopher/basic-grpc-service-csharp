using BasicGrpcService.Basic.Service.V1;
using Grpc.Core;

namespace BasicGrpc.Service.Features.Talk;

/// <summary>
/// Talk feature (bidirectional streaming): feeds each client message through an
/// <see cref="Eliza"/> chatbot and streams the reply back immediately.
/// </summary>
/// <remarks>
/// A single <see cref="Eliza"/> instance is created per call so that conversation
/// memory is kept for the lifetime of the stream but never shared between clients.
/// </remarks>
public sealed class TalkHandler
{
    /// <summary>Runs the conversation until the client completes its request stream.</summary>
    public async Task HandleAsync(
        IAsyncStreamReader<TalkRequest> requestStream,
        IServerStreamWriter<TalkResponse> responseStream,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(requestStream);
        ArgumentNullException.ThrowIfNull(responseStream);

        var eliza = new Eliza();

        await foreach (var request in requestStream.ReadAllAsync(cancellationToken))
        {
            await responseStream.WriteAsync(new TalkResponse { Answer = eliza.Reply(request.Message) }, cancellationToken);
        }
    }
}

/// <summary>DI registration for the Talk feature.</summary>
public static class TalkFeature
{
    /// <summary>Registers <see cref="TalkHandler"/>.</summary>
    public static IServiceCollection AddTalkFeature(this IServiceCollection services)
        => services.AddSingleton<TalkHandler>();
}
