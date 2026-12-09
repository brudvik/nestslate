using NestSlate.Application.Pairing;

namespace NestSlate.Application.Tests;

/// <summary>Pairing codes are easy to read aloud and forgiving to type.</summary>
public class PairingCodeTests
{
    [Fact]
    public void New_codes_use_the_unambiguous_alphabet()
    {
        for (var i = 0; i < 200; i++)
        {
            var code = PairingCode.New();
            Assert.Matches("^[2-9A-HJ-NP-Z]{4}-[2-9A-HJ-NP-Z]{4}$", code);
            Assert.Equal(code, PairingCode.Format(PairingCode.Normalize(code)!));
        }
    }

    [Theory]
    [InlineData("abcd efgh", "ABCDEFGH")]
    [InlineData(" ABCD-EFGH ", "ABCDEFGH")]
    [InlineData("ABCD-EFG0", null)]
    [InlineData("ABCD-EFG", null)]
    [InlineData(null, null)]
    public void Normalize_accepts_case_spaces_and_dashes(string? typed, string? expected) =>
        Assert.Equal(expected, PairingCode.Normalize(typed));
}
