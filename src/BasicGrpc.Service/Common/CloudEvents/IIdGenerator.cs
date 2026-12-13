namespace BasicGrpc.Service.Common.CloudEvents;

/// <summary>Produces unique identifiers. Abstracted so tests can use deterministic ids.</summary>
public interface IIdGenerator
{
    /// <summary>Returns a new unique identifier.</summary>
    string NewId();
}

/// <summary>Default <see cref="IIdGenerator"/> backed by <see cref="Guid.NewGuid"/>.</summary>
public sealed class GuidIdGenerator : IIdGenerator
{
    /// <inheritdoc />
    public string NewId() => Guid.NewGuid().ToString();
}
