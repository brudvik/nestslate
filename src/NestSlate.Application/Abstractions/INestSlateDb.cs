using Microsoft.EntityFrameworkCore;
using NestSlate.Domain.Dashboards;
using NestSlate.Domain.Devices;
using NestSlate.Domain.Families;
using NestSlate.Domain.Invitations;
using NestSlate.Domain.Lists;
using NestSlate.Domain.Meals;
using NestSlate.Domain.Messages;
using NestSlate.Domain.Occasions;
using NestSlate.Domain.Pairing;
using NestSlate.Domain.Photos;
using NestSlate.Domain.SmartHome;
using NestSlate.Domain.Platform;
using NestSlate.Domain.Sources;

namespace NestSlate.Application.Abstractions;

/// <summary>
/// The write model as command handlers see it. Implemented by the EF Core context in Infrastructure, so the
/// application layer never depends on the database provider.
/// </summary>
public interface INestSlateDb
{
    /// <summary>All families.</summary>
    DbSet<Family> Families { get; }

    /// <summary>All paired displays.</summary>
    DbSet<Device> Devices { get; }

    /// <summary>Family memberships; changed only through <see cref="Family"/>, read directly for lists.</summary>
    DbSet<FamilyMember> FamilyMembers { get; }

    /// <summary>Invitations to join a family or become a family administrator.</summary>
    DbSet<Invitation> Invitations { get; }

    /// <summary>The platform's e-mail server settings; at most one row.</summary>
    DbSet<EmailSettings> EmailSettings { get; }

    /// <summary>Boards built in NestSlate Studio.</summary>
    DbSet<Dashboard> Dashboards { get; }

    /// <summary>Displays waiting to be connected (NestSlate Connect).</summary>
    DbSet<PairingSession> PairingSessions { get; }

    /// <summary>Platform-wide source settings (the MET contact); at most one row.</summary>
    DbSet<SourceSettings> SourceSettings { get; }

    /// <summary>Families' ICS links.</summary>
    DbSet<FamilySource> FamilySources { get; }

    /// <summary>Latest fetched data per key.</summary>
    DbSet<SourceSnapshot> SourceSnapshots { get; }

    /// <summary>Messages to the families' screens.</summary>
    DbSet<FamilyMessage> FamilyMessages { get; }

    /// <summary>Families' birthdays and countdowns.</summary>
    DbSet<Occasion> Occasions { get; }

    /// <summary>Families' shopping and task lists.</summary>
    DbSet<FamilyList> FamilyLists { get; }

    /// <summary>The items on those lists; new items are added here so they are inserted, not updated.</summary>
    DbSet<ListItem> ListItems { get; }

    /// <summary>Family photos (the pictures lie in <see cref="IPhotoStore"/>).</summary>
    DbSet<FamilyPhoto> FamilyPhotos { get; }

    /// <summary>Stars members earned for finished tasks.</summary>
    DbSet<StarAward> StarAwards { get; }

    /// <summary>Families' connections to Homey and Home Assistant.</summary>
    DbSet<SmartHomeConnection> SmartHomeConnections { get; }

    /// <summary>Webhooks that post messages to families' screens.</summary>
    DbSet<MessageHook> MessageHooks { get; }

    /// <summary>Planned dinners, for the weekly menu.</summary>
    DbSet<Meal> Meals { get; }

    /// <summary>Saves the unit of work, including outbox messages for raised domain events.</summary>
    /// <param name="ct">Cancels the save.</param>
    /// <returns>The number of rows written.</returns>
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
