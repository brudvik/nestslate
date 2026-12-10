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
        Assert.Equal("Middag", new FamilyMessage(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), "  Middag \n", now).Text);
        Assert.Equal("message.text_required", Assert.Throws<DomainException>(() => new FamilyMessage(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), " ", now)).Code);
        Assert.Equal("message.text_too_long",
            Assert.Throws<DomainException>(() => new FamilyMessage(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), new string('x', 201), now)).Code);
    }
}
