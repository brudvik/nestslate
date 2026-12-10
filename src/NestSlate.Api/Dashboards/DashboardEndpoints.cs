using System.Security.Claims;
using NestSlate.Api.Auth;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Display;

namespace NestSlate.Api.Dashboards;

/// <summary>Creates a board.</summary>
/// <param name="Name">Its name.</param>
public sealed record CreateDashboardRequest(string Name);

/// <summary>Saves a board from Studio.</summary>
/// <param name="Name">Its name.</param>
/// <param name="Widgets">The complete layout.</param>
/// <param name="Layouts">Other layouts for parts of the day; left out keeps those the board has.</param>
public sealed record SaveDashboardRequest(string Name, IReadOnlyList<WidgetView> Widgets, IReadOnlyList<LayoutView>? Layouts = null);

/// <summary>A layout to show data in, as it stands in Studio.</summary>
/// <param name="Widgets">The layout.</param>
public sealed record PreviewRequest(IReadOnlyList<WidgetView> Widgets);

/// <summary>
/// NestSlate Studio's boards: list, create, read, save the whole layout, delete. Members read; administrators change
/// (checked in the handlers). A board in another family answers 404. <c>POST preview</c> gives the data a layout
/// would show, so Studio draws the widgets with real data before the board is saved.
/// </summary>
public static class DashboardEndpoints
{
    /// <summary>Maps <c>/api/families/{familyId}/dashboards</c>.</summary>
    /// <param name="app">The route builder.</param>
    public static void MapDashboardEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/families/{familyId:guid}/dashboards").RequireAuthorization();
        group.MapGet("/", (Guid familyId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<ListDashboards, IReadOnlyList<DashboardSummary>>(new ListDashboards(familyId, user.UserId()), ct));
        group.MapPost("/", async (Guid familyId, CreateDashboardRequest r, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            var id = Guid.CreateVersion7();
            await d.Send(new CreateDashboard(id, familyId, r.Name ?? "", user.UserId()), ct);
            return Results.Created($"/api/families/{familyId}/dashboards/{id}", new { id });
        });
        group.MapPost("/preview", (Guid familyId, PreviewRequest r, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<PreviewWidgetData, IReadOnlyDictionary<Guid, WidgetData>>(new PreviewWidgetData(familyId, r.Widgets ?? [], user.UserId()), ct));
        group.MapGet("/{dashboardId:guid}", (Guid familyId, Guid dashboardId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<GetDashboard, DashboardDetails>(new GetDashboard(familyId, dashboardId, user.UserId()), ct));
        group.MapPut("/{dashboardId:guid}", async (Guid familyId, Guid dashboardId, SaveDashboardRequest r, ClaimsPrincipal user,
            IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new SaveDashboard(familyId, dashboardId, r.Name ?? "", r.Widgets ?? [], user.UserId(), r.Layouts), ct);
            return Results.NoContent();
        });
        group.MapDelete("/{dashboardId:guid}", async (Guid familyId, Guid dashboardId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new DeleteDashboard(familyId, dashboardId, user.UserId()), ct);
            return Results.NoContent();
        });
    }
}
