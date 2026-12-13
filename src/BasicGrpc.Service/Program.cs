using System.Net.Quic;
using BasicGrpc.Service.Common.CloudEvents;
using BasicGrpc.Service.Common.Grpc;
using BasicGrpc.Service.Features.Background;
using BasicGrpc.Service.Features.Hello;
using BasicGrpc.Service.Features.Talk;
using BasicGrpc.Service.Grpc;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

// Transport: gRPC with a central exception → status-code boundary.
builder.Services.AddGrpc(o => o.Interceptors.Add<ExceptionInterceptor>());
builder.Services.AddGrpcReflection();

// Shared building blocks and feature slices.
builder.Services
    .AddCloudEvents()
    .AddHelloFeature()
    .AddTalkFeature()
    .AddBackgroundFeature(builder.Configuration);

// Register the gRPC health service and wire it to ASP.NET Core health checks.
builder.Services
    .AddGrpcHealthChecks(o =>
    {
        // "" = overall server status, queried by most probes when no service
        // name is specified. Include all registered checks.
        o.Services.Map("", _ => true);

        // Map the BasicService to only checks tagged "basic".
        o.Services.Map("basic.v1.BasicService", r => r.Tags.Contains("basic"));
    })
    .AddCheck("self", () => HealthCheckResult.Healthy(), tags: ["basic"]);

var app = builder.Build();

// Diagnose QUIC/HTTP3 support early — Kestrel silently skips HTTP/3
// if QUIC is unavailable, with no warning logged at default log levels.
if (app.Logger.IsEnabled(LogLevel.Information))
{
#pragma warning disable CA1848 // One-off startup log; LoggerMessage source-gen is overkill here.
    app.Logger.LogInformation("QUIC (HTTP/3) supported on this system: {Supported}", QuicListener.IsSupported);
#pragma warning restore CA1848
}

app.MapGrpcService<BasicServiceV1>();

// Health checks are available in every environment —
// Kubernetes, load balancers, and monitoring tools rely on them in production.
app.MapGrpcHealthChecksService();

// Reflection is development-only — it exposes your full schema.
if (app.Environment.IsDevelopment())
{
    app.MapGrpcReflectionService();
}

await app.RunAsync();

/// <summary>Entry point; declared partial so integration tests can use <c>WebApplicationFactory&lt;Program&gt;</c>.</summary>
public partial class Program;
