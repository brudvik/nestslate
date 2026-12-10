using NestSlate.Domain.Common;
using NestSlate.Domain.Dashboards;

namespace NestSlate.Domain.Tests;

/// <summary>A saved layout fits the 12×8 grid, never overlaps and respects each widget's minimum size.</summary>
public class DashboardTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 7, 42, 0, DateTimeKind.Utc);

    private static Dashboard NewBoard() => new(Guid.CreateVersion7(), Guid.NewGuid(), "Kjøkken", Now);

    private static WidgetPlacement W(string kind, int x, int y, int w, int h, string settings = "{}") =>
        new(Guid.NewGuid(), kind, x, y, w, h, settings);

    [Fact]
    public void Save_replaces_name_and_layout()
    {
        var board = NewBoard();
        board.Save(" Gang ", [W("clock", 0, 0, 4, 3), W("calendar", 4, 0, 8, 8)], Now.AddMinutes(1));

        Assert.Equal("Gang", board.Name);
        Assert.Equal(2, board.Widgets.Count);
        Assert.Equal(Now.AddMinutes(1), board.UpdatedAtUtc);
    }

    [Theory]
    [InlineData("clock", 10, 0, 4, 2, "dashboard.outside_grid")]
    [InlineData("clock", 0, 7, 2, 2, "dashboard.outside_grid")]
    [InlineData("clock", -1, 0, 2, 2, "dashboard.outside_grid")]
    [InlineData("calendar", 0, 0, 3, 1, "dashboard.too_small")]
    [InlineData("radio", 0, 0, 2, 2, "dashboard.unknown_widget")]
    public void Invalid_widgets_are_refused(string kind, int x, int y, int w, int h, string code)
    {
        var e = Assert.Throws<DomainException>(() => NewBoard().Save("Kjøkken", [W(kind, x, y, w, h)], Now));
        Assert.Equal(code, e.Code);
    }

    [Fact]
    public void Overlapping_widgets_are_refused()
    {
        var e = Assert.Throws<DomainException>(() => NewBoard().Save("Kjøkken", [W("clock", 0, 0, 4, 4), W("waste", 3, 3, 2, 2)], Now));
        Assert.Equal("dashboard.overlap", e.Code);
    }

    [Fact]
    public void Widgets_on_the_same_cells_are_a_stack_of_at_most_four()
    {
        var board = NewBoard();
        board.Save("Kjøkken", [W("shopping", 0, 0, 4, 3), W("tasks", 0, 0, 4, 3), W("clock", 0, 0, 4, 3)], Now);
        Assert.Equal(["shopping", "tasks", "clock"], board.Widgets.Select(w => w.Kind));
        var e = Assert.Throws<DomainException>(() => board.Save("Kjøkken",
            [W("shopping", 0, 0, 4, 3), W("tasks", 0, 0, 4, 3), W("clock", 0, 0, 4, 3), W("messages", 0, 0, 4, 3), W("weather", 0, 0, 4, 3)], Now));
        Assert.Equal("dashboard.stack_too_big", e.Code);
        Assert.Equal("dashboard.overlap",
            Assert.Throws<DomainException>(() => board.Save("Kjøkken", [W("clock", 0, 0, 4, 3), W("weather", 0, 0, 4, 2)], Now)).Code);
    }

    [Fact]
    public void A_board_can_have_other_layouts_for_parts_of_the_day()
    {
        var board = NewBoard();
        var evening = new BoardLayout(Guid.NewGuid(), " Kveld ", 17 * 60, 22 * 60, [W("clock", 0, 0, 12, 8)]);
        board.Save("Kjøkken", [W("calendar", 0, 0, 6, 4)], [evening], Now);
        var saved = Assert.Single(board.Layouts);
        Assert.Equal(("Kveld", 17 * 60, 22 * 60, "clock"), (saved.Name, saved.StartMinute, saved.EndMinute, Assert.Single(saved.Widgets).Kind));

        board.Save("Kjøkken", [W("weather", 0, 0, 3, 2)], Now);
        Assert.Single(board.Layouts);
    }

    [Fact]
    public void Layouts_are_checked_like_the_board()
    {
        var board = NewBoard();
        BoardLayout L(int start, int end, string name = "Kveld", params WidgetPlacement[] widgets) => new(Guid.NewGuid(), name, start, end, widgets);
        string Code(params BoardLayout[] layouts) =>
            Assert.Throws<DomainException>(() => board.Save("Kjøkken", [W("clock", 0, 0, 2, 2)], layouts, Now)).Code;

        Assert.Equal("dashboard.invalid_layout_time", Code(L(600, 600)));
        Assert.Equal("dashboard.invalid_layout_time", Code(L(0, 1440)));
        Assert.Equal("dashboard.layout_name_required", Code(L(0, 60, " ")));
        Assert.Equal("dashboard.overlap", Code(L(0, 60, "Kveld", W("clock", 0, 0, 4, 4), W("weather", 3, 3, 2, 2))));
        Assert.Equal("dashboard.too_many_layouts", Code(L(0, 60), L(60, 120), L(120, 180), L(180, 240)));
        var shared = W("clock", 0, 0, 2, 2);
        Assert.Equal("dashboard.duplicate_widget",
            Assert.Throws<DomainException>(() => board.Save("Kjøkken", [shared], [L(0, 60, "Kveld", shared)], Now)).Code);
    }

    [Fact]
    public void Touching_widgets_are_fine()
    {
        var board = NewBoard();
        board.Save("Kjøkken", [W("clock", 0, 0, 4, 4), W("waste", 4, 0, 2, 2), W("weather", 0, 4, 3, 2)], Now);
        Assert.Equal(3, board.Widgets.Count);
    }

    [Theory]
    [InlineData("[]")]
    [InlineData("not json")]
    public void Settings_must_be_a_json_object(string settings)
    {
        var e = Assert.Throws<DomainException>(() => NewBoard().Save("Kjøkken", [W("clock", 0, 0, 2, 2, settings)], Now));
        Assert.Equal("dashboard.invalid_settings", e.Code);
    }

    [Fact]
    public void A_failed_save_changes_nothing()
    {
        var board = NewBoard();
        board.Save("Kjøkken", [W("clock", 0, 0, 2, 2)], Now);
        Assert.Throws<DomainException>(() => board.Save("Nytt", [W("clock", 0, 0, 2, 2), W("clock", 1, 1, 2, 2)], Now.AddHours(1)));

        Assert.Equal("Kjøkken", board.Name);
        Assert.Single(board.Widgets);
    }

    [Fact]
    public void Same_widget_twice_is_refused()
    {
        var w = W("clock", 0, 0, 2, 2);
        var e = Assert.Throws<DomainException>(() => NewBoard().Save("Kjøkken", [w, w with { X = 4 }], Now));
        Assert.Equal("dashboard.duplicate_widget", e.Code);
    }
}
