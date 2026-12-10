using System.Text.Json;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Dashboards;
using NestSlate.Application.Devices;
using NestSlate.Application.Display;
using NestSlate.Application.Pairing;
using NestSlate.Application.Photos;
using NestSlate.Domain.Common;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>
/// Photos on MySQL 8.4: members add them, only the uploader or an administrator removes them, and a display gets a
/// picture only while it shows a photo widget it may show.
/// </summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlPhotoTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    private static readonly byte[] Picture =
    [
        0xFF, 0xD8, 0xFF, 0xC0, 0x00, 0x0B, 0x08, 0x02, 0x58, 0x03, 0x20, 0x01, 0x01, 0x11, 0x00, 0xFF, 0xD9,
    ];

    [Fact]
    public async Task Members_share_photos_and_displays_show_them()
    {
        var p = await StartAsync(mysql);
        var (family, admin, member, outsider) = await MySqlFamilyContentTests.FamilyAsync(p);
        var photo = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new UploadFamilyPhoto(photo, family, Picture, member)));
        await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d => d.Send(new UploadFamilyPhoto(Guid.CreateVersion7(), family, "<svg/>"u8.ToArray(), member))));
        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(p, d => d.Send(new UploadFamilyPhoto(Guid.CreateVersion7(), family, Picture, outsider))));

        var listed = Assert.Single(await InScopeAsync(p, d => d.Query<ListFamilyPhotos, IReadOnlyList<FamilyPhotoView>>(new ListFamilyPhotos(family, admin))));
        Assert.Equal((photo, "Ola Berg", 800, 600, true), (listed.Id, listed.UploadedBy, listed.Width, listed.Height, listed.CanDelete));
        await using (var file = await InScopeAsync(p, d => d.Query<GetFamilyPhoto, Stream>(new GetFamilyPhoto(family, photo, admin))))
            Assert.Equal(Picture.Length, file.Length);

        var board = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateDashboard(board, family, "Stua", admin)));
        var (code, token, device) = (PairingCode.New(), SecretToken.New(), Guid.CreateVersion7());
        await InScopeAsync(p, d => d.Send(new StartPairing(Guid.CreateVersion7(), code, token, "test")));
        await InScopeAsync(p, d => d.Send(new ApprovePairing(code, device, family, "Stua", admin)));
        await InScopeAsync(p, d => d.Send(new ChooseDeviceDashboard(family, device, board, admin)));
        Task<Stream> Display() => InScopeAsync(p, d => d.Query<GetDisplayPhoto, Stream>(new GetDisplayPhoto(token, photo)));
        await Assert.ThrowsAsync<NotFoundException>(Display);

        var widget = new WidgetView(Guid.NewGuid(), "photos", 0, 0, 4, 3, JsonDocument.Parse("""{"private":true}""").RootElement.Clone());
        await InScopeAsync(p, d => d.Send(new SaveDashboard(family, board, "Stua", [widget], admin)));
        await using (var shown = await Display()) Assert.Equal(Picture.Length, shown.Length);
        var data = (await InScopeAsync(p, d => d.Query<GetDisplayBoard, DisplayBoard?>(new GetDisplayBoard(token))))!.Data[widget.Id].Data!.Value;
        Assert.Equal(photo, data.GetProperty("photos")[0].GetProperty("id").GetGuid());

        await InScopeAsync(p, d => d.Send(new SetDeviceSharedSpace(family, device, true, admin)));
        await Assert.ThrowsAsync<NotFoundException>(Display);

        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(p, d => d.Send(new DeleteFamilyPhoto(family, photo, outsider))));
        await InScopeAsync(p, d => d.Send(new DeleteFamilyPhoto(family, photo, admin)));
        await Assert.ThrowsAsync<NotFoundException>(() => InScopeAsync(p, d => d.Query<GetFamilyPhoto, Stream>(new GetFamilyPhoto(family, photo, member))));
    }
}
