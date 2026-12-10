using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NestSlate.Application.Families;
using NestSlate.Application.Platform;
using NestSlate.Application.Sources;
using NestSlate.Domain.Common;
using NestSlate.Domain.Sources;
using NestSlate.Infrastructure.Persistence;
using static NestSlate.IntegrationTests.ApplicationHost;

namespace NestSlate.IntegrationTests;

/// <summary>Min Renovasjon on MySQL 8.4: the key is stored encrypted, never shown, and addresses need it.</summary>
/// <param name="mysql">The shared container.</param>
public sealed class MySqlWasteKeyTests(MySqlFixture mysql) : IClassFixture<MySqlFixture>
{
    /// <summary>Without a key no address can be added; with one, the address becomes a waste source due for fetching.</summary>
    [Fact]
    public async Task Addresses_need_the_site_administrators_key()
    {
        var p = await StartAsync(mysql);
        var admin = await AccountAsync(p, "Kari");
        var family = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(new CreateFamily(family, "Familien Berg", admin, "nb")));
        AddWasteAddress Add(Guid id) => new(id, family, "Tømming", "3803", "Storgata", 1234, 12, admin);

        await InScopeAsync(p, d => d.Send(new ConfigureWasteKey(null, admin)));
        var off = await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d => d.Send(Add(Guid.CreateVersion7()))));
        Assert.Equal("sources.waste_off", off.Code);

        await InScopeAsync(p, d => d.Send(new ConfigureWasteKey("  test-nokkel-123  ", admin)));
        Assert.True((await InScopeAsync(p, d => d.Query<GetSourceSettings, SourceSettingsView>(new GetSourceSettings()))).WasteKeySet);
        Assert.Equal("test-nokkel-123", await InScopeAsync(p, d => d.Query<GetWasteKey, string?>(new GetWasteKey())));
        await using (var scope = p.CreateAsyncScope())
        {
            var stored = await scope.ServiceProvider.GetRequiredService<NestSlateDbContext>().SourceSettings.Select(s => s.WasteKeyProtected).SingleAsync();
            Assert.DoesNotContain("test-nokkel-123", stored);
        }

        var source = Guid.CreateVersion7();
        await InScopeAsync(p, d => d.Send(Add(source)));
        var listed = Assert.Single(await InScopeAsync(p, d => d.Query<ListFamilySources, IReadOnlyList<FamilySourceView>>(new ListFamilySources(family, admin))));
        Assert.Equal((SourceKind.Waste, WasteAddress.Host), (listed.Kind, listed.Host));

        var bad = await Assert.ThrowsAsync<DomainException>(() => InScopeAsync(p, d => d.Send(new ConfigureWasteKey("med mellomrom", admin))));
        Assert.Equal("sources.waste_key_invalid", bad.Code);
        var address = await Assert.ThrowsAsync<DomainException>(() =>
            InScopeAsync(p, d => d.Send(new AddWasteAddress(Guid.CreateVersion7(), family, "X", "38", "Storgata", 1, 1, admin))));
        Assert.Equal("source.address_invalid", address.Code);

        await InScopeAsync(p, d => d.Send(new ConfigureWasteKey("", admin)));
        Assert.Null(await InScopeAsync(p, d => d.Query<GetWasteKey, string?>(new GetWasteKey())));
    }
}
