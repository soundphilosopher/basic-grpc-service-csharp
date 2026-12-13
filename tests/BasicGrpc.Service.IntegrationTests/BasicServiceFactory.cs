using BasicGrpc.Service.Features.Background;
using BasicGrpcService.Basic.Service.V1;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace BasicGrpc.Service.IntegrationTests;

/// <summary>
/// Hosts the real service in-memory (TestServer, HTTP/2) with the slow fake external client
/// replaced by an instant one, so tests exercise the full gRPC pipeline quickly.
/// </summary>
public sealed class BasicServiceFactory : WebApplicationFactory<Program>
{
    private sealed class InstantClient : IExternalServiceClient
    {
        public Task<SomeServiceResponse> CallAsync(string name, string type, CancellationToken cancellationToken)
            => Task.FromResult(new SomeServiceResponse
            {
                Id = name, Name = name, Version = "1.0", Data = new SomeServiceData { Type = type, Value = "test" },
            });
    }

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.ConfigureTestServices(services =>
            services.Replace(ServiceDescriptor.Singleton<IExternalServiceClient, InstantClient>()));
    }

    public GrpcChannel CreateChannel()
        => GrpcChannel.ForAddress(Server.BaseAddress, new GrpcChannelOptions { HttpHandler = Server.CreateHandler() });
}
