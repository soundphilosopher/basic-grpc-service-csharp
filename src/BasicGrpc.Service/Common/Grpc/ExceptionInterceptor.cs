using System.ComponentModel.DataAnnotations;
using Grpc.Core;
using Grpc.Core.Interceptors;

namespace BasicGrpc.Service.Common.Grpc;

/// <summary>
/// Central error boundary for all gRPC calls: translates exceptions into well-defined
/// <see cref="RpcException"/> status codes and logs unexpected failures.
/// </summary>
/// <remarks>
/// <list type="table">
///   <listheader><term>Exception</term><description>Status</description></listheader>
///   <item><term><see cref="RpcException"/></term><description>Passed through unchanged.</description></item>
///   <item><term><see cref="ValidationException"/></term><description><see cref="StatusCode.InvalidArgument"/> with the validation message.</description></item>
///   <item><term><see cref="OperationCanceledException"/> after client cancel</term><description><see cref="StatusCode.Cancelled"/>.</description></item>
///   <item><term>Anything else</term><description><see cref="StatusCode.Internal"/> with a generic message; details are logged, never leaked.</description></item>
/// </list>
/// </remarks>
public sealed partial class ExceptionInterceptor(ILogger<ExceptionInterceptor> logger) : Interceptor
{
    /// <inheritdoc />
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request, ServerCallContext context, UnaryServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            return await continuation(request, context);
        }
        catch (Exception ex) when (ex is not RpcException)
        {
            throw Translate(ex, context);
        }
    }

    /// <inheritdoc />
    public override async Task<TResponse> ClientStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream, ServerCallContext context,
        ClientStreamingServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            return await continuation(requestStream, context);
        }
        catch (Exception ex) when (ex is not RpcException)
        {
            throw Translate(ex, context);
        }
    }

    /// <inheritdoc />
    public override async Task ServerStreamingServerHandler<TRequest, TResponse>(
        TRequest request, IServerStreamWriter<TResponse> responseStream, ServerCallContext context,
        ServerStreamingServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            await continuation(request, responseStream, context);
        }
        catch (Exception ex) when (ex is not RpcException)
        {
            throw Translate(ex, context);
        }
    }

    /// <inheritdoc />
    public override async Task DuplexStreamingServerHandler<TRequest, TResponse>(
        IAsyncStreamReader<TRequest> requestStream, IServerStreamWriter<TResponse> responseStream,
        ServerCallContext context, DuplexStreamingServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            await continuation(requestStream, responseStream, context);
        }
        catch (Exception ex) when (ex is not RpcException)
        {
            throw Translate(ex, context);
        }
    }

    private RpcException Translate(Exception ex, ServerCallContext context)
    {
        switch (ex)
        {
            case ValidationException validation:
                LogInvalidArgument(context.Method, validation.Message);
                return new RpcException(new Status(StatusCode.InvalidArgument, validation.Message));

            case OperationCanceledException when context.CancellationToken.IsCancellationRequested:
                return new RpcException(new Status(StatusCode.Cancelled, "The call was cancelled."));

            default:
                LogUnhandled(ex, context.Method);
                return new RpcException(new Status(StatusCode.Internal, "An internal error occurred."));
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Rejected invalid request to {Method}: {Reason}")]
    private partial void LogInvalidArgument(string method, string reason);

    [LoggerMessage(Level = LogLevel.Error, Message = "Unhandled exception in {Method}")]
    private partial void LogUnhandled(Exception exception, string method);
}
