using System.Text.Json;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Devices;
using NestSlate.Application.Display;
using NestSlate.Application.Meals;
using NestSlate.Application.Pairing;
using NestSlate.Domain.Common;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>
/// The dinner plan: members set, change and clear a day; outsiders cannot; days outside the window are refused; and a
/// menu widget on a screen gets the dinners.
/// </summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlMealTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    [Fact]
    public async Task Members_plan_dinners_and_screens_show_them()
    {
        var p = await StartAsync(mysql);
        var (family, admin, member, outsider) = await MySqlFamilyContentTests.FamilyAsync(p);
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        await InScopeAsync(p, d => d.Send(new SetMeal(family, today, "Taco", member)));
        await InScopeAsync(p, d => d.Send(new SetMeal(family, today.AddDays(1), "Fiskegrateng", admin)));
        await InScopeAsync(p, d => d.Send(new SetMeal(family, today.AddDays(2), "Pizza", member)));
        await InScopeAsync(p, d => d.Send(new SetMeal(family, today.AddDays(1), "Fiskekaker", member)));
        await InScopeAsync(p, d => d.Send(new SetMeal(family, today.AddDays(2), "  ", member)));
        await InScopeAsync(p, d => d.Send(new SetMeal(family, today.AddDays(3), "", member)));
        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(p, d => d.Send(new SetMeal(family, today, "Hei", outsider))));
        var late = await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d => d.Send(new SetMeal(family, today.AddDays(400), "Hei", member))));
        Assert.Equal("meal.invalid_date", late.Code);
        var tooLong = await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d => d.Send(new SetMeal(family, today, new string('x', 101), member))));
        Assert.Equal("meal.text_too_long", tooLong.Code);

        var meals = await InScopeAsync(p, d => d.Query<ListMeals, IReadOnlyList<MealView>>(new ListMeals(family, today, today.AddDays(6), member)));
        Assert.Equal([new MealView(today, "Taco"), new MealView(today.AddDays(1), "Fiskekaker")], meals);

        var board = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateDashboard(board, family, "Kjøkken", admin)));
        var menu = new WidgetView(Guid.NewGuid(), "menu", 0, 0, 3, 3, JsonDocument.Parse("{}").RootElement.Clone());
        await InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Kjøkken", [menu], admin)));
        var (code, token, device) = (PairingCode.New(), SecretToken.New(), Guid.CreateVersion7());
        await InScopeAsync(p, d => d.Send(new StartPairing(Guid.CreateVersion7(), code, token, "test")));
        await InScopeAsync(p, d => d.Send(new ApprovePairing(code, device, family, "Kjøkken", admin)));
        await InScopeAsync(p, d => d.Send(new ChooseDeviceDashboard(family, device, board, admin)));
        var shown = (await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token))))!;
        var data = shown.Data[menu.Id].Data!.Value.GetProperty("meals");
        Assert.Equal(2, data.GetArrayLength());
        Assert.Equal(today.ToString("yyyy-MM-dd"), data[0].GetProperty("date").GetString());
        Assert.Equal("Taco", data[0].GetProperty("text").GetString());
    }
}
