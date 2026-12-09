namespace NestSlate.Application.Abstractions;

public interface IClock
{
    DateTime UtcNow { get; }
}

internal sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
