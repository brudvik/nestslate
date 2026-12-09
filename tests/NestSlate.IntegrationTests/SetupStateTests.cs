using NestSlate.Infrastructure.Identity;

namespace NestSlate.IntegrationTests;

/// <summary>The first-run setup code: readable, random per process, and compared forgivingly but exactly.</summary>
public sealed class SetupStateTests
{
    /// <summary>The code has the form XXXX-XXXX without look-alike characters.</summary>
    [Fact]
    public void Code_is_eight_unambiguous_characters()
    {
        Assert.Matches("^[A-HJ-NP-Z2-9]{4}-[A-HJ-NP-Z2-9]{4}$", new SetupState().Code);
    }

    /// <summary>Case, spaces and the dash do not matter; a different code does.</summary>
    [Fact]
    public void Matching_ignores_case_and_separators()
    {
        var setup = new SetupState();
        Assert.True(setup.Matches(setup.Code.ToLowerInvariant().Replace("-", " ", StringComparison.Ordinal)));
        Assert.False(setup.Matches("AAAA-AAAA") && setup.Code != "AAAA-AAAA");
        Assert.False(setup.Matches(null));
        Assert.False(setup.Matches(""));
    }

    /// <summary>Two processes get different codes.</summary>
    [Fact]
    public void Each_process_gets_its_own_code() => Assert.NotEqual(new SetupState().Code, new SetupState().Code);
}
