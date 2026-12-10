namespace NestSlate.Domain.Devices;

/// <summary>What a display does during its night hours.</summary>
public enum NightMode
{
    /// <summary>The same board day and night.</summary>
    Off = 0,

    /// <summary>The board stays, much darker, so it does not light up the room.</summary>
    Dim = 1,

    /// <summary>Only a dim clock, the quietest choice for a bedroom or a hall.</summary>
    Clock = 2,
}
