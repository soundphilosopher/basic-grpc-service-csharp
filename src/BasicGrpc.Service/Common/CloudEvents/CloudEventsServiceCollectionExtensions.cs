namespace BasicGrpc.Service.Common.CloudEvents;

/// <summary>DI registration for the CloudEvents building blocks.</summary>
public static class CloudEventsServiceCollectionExtensions
{
    /// <summary>Registers <see cref="ICloudEventFactory"/>, <see cref="IIdGenerator"/> and the system <see cref="TimeProvider"/>.</summary>
    public static IServiceCollection AddCloudEvents(this IServiceCollection services)
    {
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<IIdGenerator, GuidIdGenerator>();
        services.AddSingleton<ICloudEventFactory, CloudEventFactory>();
        return services;
    }
}
