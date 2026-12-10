using System.Text.Json;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Display;
using NestSlate.Application.Lists;
using NestSlate.Domain.Common;
using NestSlate.Domain.Lists;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>Lists through the real handlers on MySQL 8.4: who may do what, and what the widgets show.</summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlListFlowTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    private static WidgetView Widget(string kind, Guid listId) =>
        new(Guid.NewGuid(), kind, 0, 0, 3, 2, JsonDocument.Parse($$"""{"listId":"{{listId}}"}""").RootElement.Clone());

    /// <summary>Administrators create lists; members add, assign and tick off; widgets show what is left and who is where.</summary>
    [Fact]
    public async Task Members_work_the_lists_and_screens_show_them()
    {
        var p = await StartAsync(mysql);
        var (family, admin, member, outsider) = await MySqlFamilyContentTests.FamilyAsync(p);
        var (shopping, tasks) = (Guid.CreateVersion7(), Guid.CreateVersion7());
        await InScopeAsync(p, d => d.Send(new CreateFamilyList(shopping, family, ListKind.Shopping, "Handleliste", admin)));
        await InScopeAsync(p, d => d.Send(new CreateFamilyList(tasks, family, ListKind.Tasks, "Ukas oppgaver", admin)));
        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new CreateFamilyList(Guid.CreateVersion7(), family, ListKind.Tasks, "Mine", member))));

        async Task<Guid> Add(Guid list, string text, Guid? who, Guid actor)
        {
            var id = Guid.CreateVersion7();
            await InScopeAsync(p, d => d.Send(new AddListItem(id, family, list, text, who, actor)));
            return id;
        }
        var milk = await Add(shopping, "Melk", null, member);
        await Add(shopping, "Brød", null, admin);
        var dishes = await Add(tasks, "Ta ut av oppvaskmaskinen", member, admin);
        await Add(tasks, "Støvsuge", member, admin);
        await Add(tasks, "Handle", null, admin);
        await Assert.ThrowsAsync<DomainException>(() => Add(tasks, "Male", outsider, admin));
        await Assert.ThrowsAsync<NotFoundException>(() => Add(shopping, "Snop", null, outsider));

        await InScopeAsync(p, d => d.Send(new SetListItemDone(family, shopping, milk, true, member)));
        await InScopeAsync(p, d => d.Send(new SetListItemDone(family, tasks, dishes, true, member)));

        var (shopWidget, taskWidget) = (Widget("shopping", shopping), Widget("tasks", tasks));
        var wrongKind = Widget("shopping", tasks);
        var data = await InScopeAsync(p, d => d.Query<PreviewWidgetData, IReadOnlyDictionary<Guid, WidgetData>>(
            new PreviewWidgetData(family, [shopWidget, taskWidget, wrongKind], member)));
        var shop = data[shopWidget.Id].Data!.Value;
        Assert.Equal((1, 2, "Brød"), (shop.GetProperty("remaining").GetInt32(), shop.GetProperty("total").GetInt32(), shop.GetProperty("items")[0].GetString()));
        var people = data[taskWidget.Id].Data!.Value.GetProperty("people");
        Assert.Equal(("Ola Berg", 1, 2, "Støvsuge"), (people[0].GetProperty("name").GetString(), people[0].GetProperty("done").GetInt32(),
            people[0].GetProperty("total").GetInt32(), people[0].GetProperty("next").GetString()));
        Assert.Equal(JsonValueKind.Null, people[1].GetProperty("name").ValueKind);
        Assert.Equal("no_list", data[wrongKind.Id].Status);

        await InScopeAsync(p, d => d.Send(new ClearDoneListItems(family, shopping, member)));
        var lists = await InScopeAsync(p, d => d.Query<ListFamilyLists, IReadOnlyList<FamilyListView>>(new ListFamilyLists(family, member)));
        Assert.Equal(["Brød"], lists.Single(l => l.Id == shopping).Items.Select(i => i.Text));
        Assert.Equal("Ola Berg", lists.Single(l => l.Id == tasks).Items[0].AssigneeName);

        await Assert.ThrowsAsync<AccessDeniedException>(() => InScopeAsync(p, d => d.Send(new DeleteFamilyList(family, shopping, member))));
        await InScopeAsync(p, d => d.Send(new DeleteFamilyList(family, shopping, admin)));
        Assert.Single(await InScopeAsync(p, d => d.Query<ListFamilyLists, IReadOnlyList<FamilyListView>>(new ListFamilyLists(family, admin))));
    }
}
