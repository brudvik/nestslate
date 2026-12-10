using NestSlate.Domain.SmartHome;

namespace NestSlate.Application.Abstractions;

/// <summary>Where and how to reach a family's smart-home system, with the key decrypted for this call only.</summary>
/// <param name="ConnectionId">The connection, which also keys the short cache.</param>
/// <param name="Provider">The system.</param>
/// <param name="BaseUrl">Where it answers.</param>
/// <param name="Token">The key.</param>
public sealed record SmartHomeTarget(Guid ConnectionId, SmartHomeProvider Provider, string BaseUrl, string Token);

/// <summary>
/// One thing in the smart home as NestSlate shows it, the same for every system. Each shows one value: a Homey device
/// can give several (a thermostat gives its temperature and its target), each its own entity.
/// </summary>
/// <param name="Id">The system's own id: <c>{device}:{capability}</c> for Homey, the entity id for Home Assistant.</param>
/// <param name="Name">The name, with what is measured when a device gives several values.</param>
/// <param name="Zone">The room or area, if the system knows it.</param>
/// <param name="Kind"><c>switch</c>, <c>light</c>, <c>sensor</c>, <c>binary</c>, <c>lock</c> or <c>other</c>.</param>
/// <param name="State"><c>on</c>/<c>off</c>, <c>locked</c>/<c>unlocked</c>, a number written with a dot, or <c>null</c> when unknown.</param>
/// <param name="Unit">The unit of a number, such as <c>°C</c>.</param>
/// <param name="Switchable">Whether it is a plain on/off switch or light, the only thing a screen may change.</param>
public sealed record SmartHomeEntity(string Id, string Name, string? Zone, string Kind, string? State, string? Unit, bool Switchable);

/// <summary>A smart-home system did not answer as it should; <see cref="Code"/> is an error key.</summary>
/// <param name="code"><c>smarthome.unreachable</c>, <c>smarthome.refused</c> or <c>smarthome.invalid_answer</c>.</param>
public sealed class SmartHomeException(string code) : Exception(code)
{
    /// <summary>The error key.</summary>
    public string Code { get; } = code;
}

/// <summary>Talks to Homey and Home Assistant. Answers are kept a few seconds, so many screens make one request.</summary>
public interface ISmartHomeGateway
{
    /// <summary>Everything the system has that NestSlate can show.</summary>
    /// <param name="target">The system.</param>
    /// <param name="fresh">Ask again even if a recent answer is kept (when setting up, or after a switch).</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>The entities.</returns>
    /// <exception cref="SmartHomeException">The system did not answer as it should.</exception>
    Task<IReadOnlyList<SmartHomeEntity>> EntitiesAsync(SmartHomeTarget target, bool fresh, CancellationToken ct);

    /// <summary>Switches an on/off entity.</summary>
    /// <param name="target">The system.</param>
    /// <param name="entityId">The entity, as <see cref="SmartHomeEntity.Id"/>.</param>
    /// <param name="on">On or off.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>A task.</returns>
    /// <exception cref="SmartHomeException">The system refused or did not answer.</exception>
    Task SwitchAsync(SmartHomeTarget target, string entityId, bool on, CancellationToken ct);
}
