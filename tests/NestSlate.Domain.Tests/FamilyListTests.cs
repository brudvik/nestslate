using NestSlate.Domain.Common;
using NestSlate.Domain.Lists;

namespace NestSlate.Domain.Tests;

/// <summary>Lists hold items that are ticked off and cleared; only task lists give items to someone.</summary>
public class FamilyListTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private static FamilyList New(ListKind kind) => new(Guid.NewGuid(), Guid.NewGuid(), kind, " Handleliste ", Guid.NewGuid(), Now);

    [Fact]
    public void Items_are_added_ticked_and_cleared()
    {
        var list = New(ListKind.Shopping);
        Assert.Equal("Handleliste", list.Name);
        var milk = list.AddItem(Guid.NewGuid(), " Melk ", null, Guid.NewGuid(), Now);
        var bread = list.AddItem(Guid.NewGuid(), "Brød", null, Guid.NewGuid(), Now);
        list.SetDone(milk.Id, true, Now);
        Assert.Equal((true, Now), (milk.Done, milk.DoneAtUtc));
        list.SetDone(milk.Id, false, Now);
        Assert.Null(milk.DoneAtUtc);
        list.SetDone(bread.Id, true, Now);
        Assert.Equal(1, list.ClearDone());
        Assert.Equal(["Melk"], list.Items.Select(i => i.Text));
        list.RemoveItem(milk.Id);
        Assert.Empty(list.Items);
        Assert.Equal("list.item_not_found", Assert.Throws<DomainException>(() => list.SetDone(milk.Id, true, Now)).Code);
    }

    [Fact]
    public void Only_tasks_are_given_to_someone()
    {
        Assert.Equal("list.assignee_not_allowed",
            Assert.Throws<DomainException>(() => New(ListKind.Shopping).AddItem(Guid.NewGuid(), "Melk", Guid.NewGuid(), Guid.NewGuid(), Now)).Code);
        var emma = Guid.NewGuid();
        Assert.Equal(emma, New(ListKind.Tasks).AddItem(Guid.NewGuid(), "Støvsuge", emma, Guid.NewGuid(), Now).AssigneeId);
    }

    [Fact]
    public void Lists_and_items_have_limits()
    {
        Assert.Equal("list.name_required", Assert.Throws<DomainException>(() => new FamilyList(Guid.NewGuid(), Guid.NewGuid(), ListKind.Tasks, " ", Guid.NewGuid(), Now)).Code);
        Assert.Equal("list.invalid_kind", Assert.Throws<DomainException>(() => New((ListKind)7)).Code);
        var list = New(ListKind.Shopping);
        Assert.Equal("list.item_required", Assert.Throws<DomainException>(() => list.AddItem(Guid.NewGuid(), "", null, Guid.NewGuid(), Now)).Code);
        for (var i = 0; i < FamilyList.MaxItems; i++) list.AddItem(Guid.NewGuid(), $"Ting {i}", null, Guid.NewGuid(), Now);
        Assert.Equal("list.full", Assert.Throws<DomainException>(() => list.AddItem(Guid.NewGuid(), "En til", null, Guid.NewGuid(), Now)).Code);
    }
}
