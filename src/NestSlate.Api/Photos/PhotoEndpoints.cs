using System.Security.Claims;
using NestSlate.Api.Auth;
using NestSlate.Api.Display;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;
using NestSlate.Application.Photos;
using NestSlate.Domain.Photos;

namespace NestSlate.Api.Photos;

/// <summary>
/// Family photos: members list, add and remove them in the portal; displays fetch the picture whose turn it is. Photos
/// are always served as <c>image/jpeg</c> with <c>nosniff</c>, private to the asker, never cached by proxies.
/// </summary>
public static class PhotoEndpoints
{
    /// <summary>Maps <c>/api/families/{familyId}/photos</c> and <c>/api/display/photos/{photoId}</c>.</summary>
    /// <param name="app">The endpoint builder.</param>
    public static void MapPhotoEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/families/{familyId:guid}/photos").RequireAuthorization();
        group.MapGet("/", (Guid familyId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            d.Query<ListFamilyPhotos, IReadOnlyList<FamilyPhotoView>>(new ListFamilyPhotos(familyId, user.UserId()), ct));
        // The body is the JPEG itself. image/jpeg is not a type a form on another site can send without asking first.
        group.MapPost("/", async (Guid familyId, HttpRequest request, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            if (!string.Equals(request.ContentType, "image/jpeg", StringComparison.OrdinalIgnoreCase))
                return Results.BadRequest(new { code = "photo.invalid" });
            if (request.ContentLength > FamilyPhoto.MaxBytes) return Results.BadRequest(new { code = "photo.too_large" });
            using var buffer = new MemoryStream();
            var chunk = new byte[64 * 1024];
            int read;
            while ((read = await request.Body.ReadAsync(chunk, ct)) > 0)
            {
                if (buffer.Length + read > FamilyPhoto.MaxBytes) return Results.BadRequest(new { code = "photo.too_large" });
                buffer.Write(chunk, 0, read);
            }
            var id = Guid.CreateVersion7();
            await d.Send(new UploadFamilyPhoto(id, familyId, buffer.ToArray(), user.UserId()), ct);
            return Results.Ok(new { id });
        });
        group.MapGet("/{photoId:guid}", async (Guid familyId, Guid photoId, HttpResponse response, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
            Jpeg(response, await d.Query<GetFamilyPhoto, Stream>(new GetFamilyPhoto(familyId, photoId, user.UserId()), ct)));
        group.MapDelete("/{photoId:guid}", async (Guid familyId, Guid photoId, ClaimsPrincipal user, IDispatcher d, CancellationToken ct) =>
        {
            await d.Send(new DeleteFamilyPhoto(familyId, photoId, user.UserId()), ct);
            return Results.NoContent();
        });

        app.MapGet("/api/display/photos/{photoId:guid}", async (Guid photoId, HttpRequest request, HttpResponse response, IDispatcher d, CancellationToken ct) =>
        {
            try
            {
                return Jpeg(response, await d.Query<GetDisplayPhoto, Stream>(new GetDisplayPhoto(DisplayEndpoints.BearerToken(request), photoId), ct));
            }
            catch (AccessDeniedException)
            {
                return Results.Unauthorized();
            }
        });
    }

    private static IResult Jpeg(HttpResponse response, Stream file)
    {
        response.Headers.XContentTypeOptions = "nosniff";
        // A photo never changes under its id, so the browser may keep it; nobody else may.
        response.Headers.CacheControl = "private, max-age=86400, immutable";
        return Results.Stream(file, "image/jpeg");
    }
}
