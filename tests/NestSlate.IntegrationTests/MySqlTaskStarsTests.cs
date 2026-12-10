using System.Text.Json;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Display;
using NestSlate.Application.Lists;
using NestSlate.Domain.Lists;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>Stars on MySQL 8.4: earned for a finished task given to someone, once, taken back on un-ticking, kept when cleared.</summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlTaskStarsTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    [Fact]
    public async Task Finished_tasks_earn_stars_for_the_week()
    {
        var p = await StartAsync(mysql);
        var (family, admin, member, _) = await MySqlFamilyContentTests.FamilyAsync(p);
        var tasks = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateFamilyList(tasks, family, ListKind.Tasks, "Ukas oppgaver", admin)));
        async Task<Guid> Add(string text, Guid? who)
        {
            var id = Guid.CreateVersion7();
            await InScopeAsync(p, d => d.Send(new AddListItem(id, family, tasks, text, who, admin)));
            return id;
        }
        var (dishes, vacuum, shop) = (await Add("Oppvask", member), await Add("Støvsuge", member), await Add("Handle", null));
        var widget = new WidgetView(Guid.NewGuid(), "tasks", 0, 0, 3, 2, JsonDocument.Parse($$"""{"listId":"{{tasks}}"}""").RootElement.Clone());
        async Task<JsonElement> People() => (await InScopeAsync(p, d => d.Query<PreviewWidgetData, IReadOnlyDictionary<Guid, WidgetData>>(
            new PreviewWidgetData(family, [widget], admin))))[widget.Id].Data!.Value.GetProperty("people");

        await InScopeAsync(p, d => d.Send(new SetListItemDone(family, tasks, dishes, true, member)));
        await InScopeAsync(p, d => d.Send(new SetListItemDone(family, tasks, dishes, true, member)));
        await InScopeAsync(p, d => d.Send(new SetListItemDone(family, tasks, vacuum, true, admin)));
        await InScopeAsync(p, d => d.Send(new SetListItemDone(family, tasks, shop, true, admin)));
        var people = await People();
        Assert.Equal(2, people[0].GetProperty("stars").GetInt32());
        Assert.Equal(JsonValueKind.Null, people[1].GetProperty("stars").ValueKind);

        await InScopeAsync(p, d => d.Send(new SetListItemDone(family, tasks, vacuum, false, admin)));
        Assert.Equal(1, (await People())[0].GetProperty("stars").GetInt32());

        await InScopeAsync(p, d => d.Send(new ClearDoneListItems(family, tasks, admin)));
        await Add("Rydde rommet", member);
        Assert.Equal(1, (await People())[0].GetProperty("stars").GetInt32());
    }
}
