namespace NestSlate.Application.Abstractions;

/// <summary>The current time. Injected instead of <see cref="DateTime.UtcNow"/> so handlers can be tested.</summary>
public interface IClock
{
    /// <summary>The current time in UTC.</summary>
    DateTime UtcNow { get; }
}

/// <summary>The real clock.</summary>
internal sealed class SystemClock : IClock
{
    /// <inheritdoc />
    public DateTime UtcNow => DateTime.UtcNow;
}
