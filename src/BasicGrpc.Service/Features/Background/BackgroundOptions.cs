using System.ComponentModel.DataAnnotations;

namespace BasicGrpc.Service.Features.Background;

/// <summary>Configuration for the Background feature (section <c>Background</c>).</summary>
public sealed class BackgroundOptions
{
    /// <summary>The configuration section name.</summary>
    public const string SectionName = "Background";

    /// <summary>Upper bound for <c>BackgroundRequest.processes</c>; protects the server from unbounded fan-out.</summary>
    [Range(1, 10_000)]
    public int MaxProcesses { get; set; } = 100;

    /// <summary>Timeout for a single external service call. A call exceeding it is recorded as failed.</summary>
    [Range(typeof(TimeSpan), "00:00:00.001", "00:10:00")]
    public TimeSpan CallTimeout { get; set; } = TimeSpan.FromSeconds(5);
}
