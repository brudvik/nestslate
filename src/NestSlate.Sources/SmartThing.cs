namespace NestSlate.Sources;

/// <summary>One value from a smart-home system, read the same way from Homey and Home Assistant.</summary>
/// <param name="Id">The system's id: <c>{device}:{capability}</c> for Homey, the entity id for Home Assistant.</param>
/// <param name="Name">The name.</param>
/// <param name="Zone">The room, if known.</param>
/// <param name="Kind"><c>switch</c>, <c>light</c>, <c>sensor</c>, <c>binary</c> or <c>lock</c>.</param>
/// <param name="State"><c>on</c>/<c>off</c>, <c>locked</c>/<c>unlocked</c>, a number with a dot, or <c>null</c> when unknown.</param>
/// <param name="Unit">The unit of a number.</param>
/// <param name="Switchable">Whether a screen allowed to may switch it: plain lights, plugs and switches only.</param>
public sealed record SmartThing(string Id, string Name, string? Zone, string Kind, string? State, string? Unit, bool Switchable);
