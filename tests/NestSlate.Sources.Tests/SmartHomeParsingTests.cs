using NestSlate.Sources;

namespace NestSlate.Sources.Tests;

/// <summary>Homey and Home Assistant answers become the same things; only plain lights and plugs may be switched.</summary>
public sealed class SmartHomeParsingTests
{
    private const string HomeyDevices_ = """
    {
      "d1": { "id": "aaaaaaaa-1111-2222-3333-444444444444", "name": "Taklampe", "class": "light", "zone": "z1",
              "capabilitiesObj": { "onoff": { "value": true, "setable": true }, "dim": { "value": 0.4 } } },
      "d2": { "id": "bbbbbbbb-1111-2222-3333-444444444444", "name": "Termostat", "class": "thermostat", "zone": "z2",
              "capabilitiesObj": { "measure_temperature": { "value": 21.46, "title": "Temperatur", "units": "°C" },
                                   "target_temperature": { "value": 22, "title": "Mål" }, "onoff": { "value": false } } },
      "d3": { "id": "cccccccc-1111-2222-3333-444444444444", "name": "Ytterdør", "class": "lock",
              "capabilitiesObj": { "locked": { "value": true } } },
      "d4": { "id": "dddddddd-1111-2222-3333-444444444444", "name": "Uten verdier", "class": "socket" }
    }
    """;

    [Fact]
    public void Homey_devices_become_one_thing_per_capability_with_rooms()
    {
        var things = HomeyDevices.Read(HomeyDevices_, """{ "z1": { "name": "Stue" }, "z2": { "name": "Kjøkken" } }""");
        var lamp = Assert.Single(things, t => t.Id == "aaaaaaaa-1111-2222-3333-444444444444:onoff");
        Assert.Equal(("Taklampe", "Stue", "light", "on", true), (lamp.Name, lamp.Zone, lamp.Kind, lamp.State, lamp.Switchable));
        var temp = Assert.Single(things, t => t.Id.EndsWith(":measure_temperature"));
        Assert.Equal(("Termostat – Temperatur", "21.46", "°C", false), (temp.Name, temp.State, temp.Unit, temp.Switchable));
        Assert.False(Assert.Single(things, t => t.Id.StartsWith("bbbbbbbb") && t.Id.EndsWith(":onoff")).Switchable);
        var door = Assert.Single(things, t => t.Kind == "lock");
        Assert.Equal(("locked", false, null), (door.State, door.Switchable, door.Zone));
        Assert.Equal(5, things.Count);
    }

    [Fact]
    public void Homey_without_zones_still_reads()
    {
        Assert.All(HomeyDevices.Read(HomeyDevices_, null), t => Assert.Null(t.Zone));
        Assert.Throws<System.Text.Json.JsonException>(() => HomeyDevices.Read("[]", null));
    }

    [Fact]
    public void Home_assistant_states_keep_known_domains()
    {
        const string json = """
        [
          { "entity_id": "light.stue", "state": "on", "attributes": { "friendly_name": "Stue" } },
          { "entity_id": "switch.kaffe", "state": "unavailable", "attributes": {} },
          { "entity_id": "lock.dor", "state": "locked", "attributes": { "friendly_name": "Dør" } },
          { "entity_id": "sensor.ute", "state": "-3.25", "attributes": { "friendly_name": "Ute", "unit_of_measurement": "°C" } },
          { "entity_id": "sensor.tekst", "state": "hei", "attributes": {} },
          { "entity_id": "climate.bad", "state": "heat", "attributes": { "friendly_name": "Bad", "current_temperature": 24 } },
          { "entity_id": "automation.x", "state": "on", "attributes": {} },
          { "entity_id": "alarm_control_panel.hus", "state": "armed_away", "attributes": {} }
        ]
        """;
        var things = HomeAssistantStates.Read(json);
        Assert.Equal(["Bad", "Dør", "Stue", "switch.kaffe", "Ute"], things.Select(t => t.Name));
        Assert.True(things.Single(t => t.Id == "light.stue").Switchable);
        Assert.Null(things.Single(t => t.Id == "switch.kaffe").State);
        Assert.False(things.Single(t => t.Id == "lock.dor").Switchable);
        Assert.Equal(("-3.25", "°C"), (things.Single(t => t.Id == "sensor.ute").State, things.Single(t => t.Id == "sensor.ute").Unit));
        Assert.Equal("24", things.Single(t => t.Id == "climate.bad").State);
    }
}
