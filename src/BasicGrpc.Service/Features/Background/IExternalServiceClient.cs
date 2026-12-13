using BasicGrpcService.Basic.Service.V1;

namespace BasicGrpc.Service.Features.Background;

/// <summary>Port to an external service called by the Background feature.</summary>
public interface IExternalServiceClient
{
    /// <summary>Calls the external service <paramref name="name"/> over the given transport <paramref name="type"/>.</summary>
    Task<SomeServiceResponse> CallAsync(string name, string type, CancellationToken cancellationToken);
}
