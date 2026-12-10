using NestSlate.Domain.Common;
using NestSlate.Domain.Messages;

namespace NestSlate.Domain.Tests;

/// <summary>A message is trimmed text of at most 200 characters.</summary>
public class FamilyMessageTests
{
    [Fact]
    public void A_message_is_trimmed_and_limited()
    {
        var now = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
        Assert.Equal("Middag", new FamilyMessage(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "  Middag \n", null, now).Text);
        Assert.Equal("message.text_required", Assert.Throws<DomainException>(() => new FamilyMessage(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), " ", null, now)).Code);
        Assert.Equal("message.text_too_long",
            Assert.Throws<DomainException>(() => new FamilyMessage(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new string('x', 201), null, now)).Code);
    }

    [Fact]
    public void A_message_may_end_within_a_year()
    {
        var now = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
        Assert.Equal(now.AddHours(2), new FamilyMessage(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Bading", now.AddHours(2), now).ExpiresAtUtc);
        foreach (var end in new[] { now, now.AddMinutes(-1), now.AddDays(400) })
            Assert.Equal("message.invalid_expiry", Assert.Throws<DomainException>(() => new FamilyMessage(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "Hei", end, now)).Code);
        Assert.Equal(now.AddDays(-1), FamilyMessage.KeepCutoff(now));
    }
}
