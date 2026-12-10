using NestSlate.Application.Abstractions;

namespace NestSlate.IntegrationTests;

/// <summary>A smart home that answers from memory and remembers what it was told to switch.</summary>
public sealed class FakeSmartHome : ISmartHomeGateway
{
    /// <summary>The key it accepts.</summary>
    public const string Key = "test-key";

    /// <summary>What it has.</summary>
    public List<SmartHomeEntity> Entities { get; } =
    [
        new("lamp:onoff", "Stuelampe", "Stue", "light", "off", null, true),
        new("lock:locked", "Ytterdør", "Gang", "lock", "locked", null, false),
        new("temp:measure_temperature", "Termometer", "Stue", "sensor", "21.5", "°C", false),
    ];

    /// <summary>Switches made, as <c>{id}={on}</c>.</summary>
    public List<string> Switched { get; } = [];

    /// <inheritdoc />
    public Task<IReadOnlyList<SmartHomeEntity>> EntitiesAsync(SmartHomeTarget target, bool fresh, CancellationToken ct) =>
        target.Token == Key ? Task.FromResult<IReadOnlyList<SmartHomeEntity>>(Entities) : throw new SmartHomeException("smarthome.refused");

    /// <inheritdoc />
    public Task SwitchAsync(SmartHomeTarget target, string entityId, bool on, CancellationToken ct)
    {
        Switched.Add($"{entityId}={on}");
        return Task.CompletedTask;
    }
}
