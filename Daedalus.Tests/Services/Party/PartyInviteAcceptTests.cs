using Daedalus.Services.Party;
using Xunit;

namespace Daedalus.Tests.Services.Party;

/// <summary>Invite auto-accept parsing of the SelectYesno prompt ("Join {name}'s party?") and the roster whitelist.</summary>
public class PartyInviteAcceptTests
{
    [Theory]
    [InlineData("Join Kilo India's party?", "Kilo India")]
    [InlineData("Join Xray Delta's party?", "Xray Delta")]
    [InlineData("  Join Sierra India's party?  ", "Sierra India")]
    public void MatchInviter_ParsesPartyInvitePrompt(string prompt, string expected)
        => Assert.Equal(expected, PartyInviteAcceptService.MatchInviter(prompt));

    [Theory]
    [InlineData("Retire to an inn room?")]
    [InlineData("Leave the party?")]
    [InlineData("")]
    [InlineData(null)]
    public void MatchInviter_IgnoresOtherPrompts(string? prompt)
        => Assert.Null(PartyInviteAcceptService.MatchInviter(prompt));

    [Fact]
    public void MatchInviter_NameWithInternalApostrophe()
        => Assert.Equal("Mi'ke Foxtrot", PartyInviteAcceptService.MatchInviter("Join Mi'ke Foxtrot's party?"));

    [Fact]
    public void IsWhitelisted_ExactNameCaseInsensitive()
    {
        var roster = new[] { "Kilo India", "Xray Delta" };
        Assert.True(PartyInviteAcceptService.IsWhitelisted("kilo india", roster));
        Assert.True(PartyInviteAcceptService.IsWhitelisted("Xray Delta", roster));
        Assert.False(PartyInviteAcceptService.IsWhitelisted("Kilo", roster));       // partial never matches
        Assert.False(PartyInviteAcceptService.IsWhitelisted("Random Stranger", roster));
        Assert.False(PartyInviteAcceptService.IsWhitelisted("Kilo India", System.Array.Empty<string>()));
    }
}
