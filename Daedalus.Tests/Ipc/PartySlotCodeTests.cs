using System.Collections.Generic;
using System.Linq;
using Daedalus.Data;
using Daedalus.Ipc;
using Xunit;

namespace Daedalus.Tests.Ipc;

/// <summary>The ordering mirrors BossMod's AutoAssignRoles, so a fleet running BossMod gets the same slots.</summary>
public sealed class PartySlotCodeTests
{
    private static ulong _cid;

    /// <summary>Content ids ascend in listed order, so listed order is the canonical order.</summary>
    private static Dictionary<string, string> Assign(params (string Sender, string Role, uint Job)[] party)
        => PartySlotCode.Assign(party.Select(p => (p.Sender, p.Role, p.Job, ++_cid)));

    [Fact]
    public void AFullPartyOfEight_FillsEverySlot()
    {
        var codes = Assign(
            ("a@W", "Tank", JobRegistry.Warrior),
            ("b@W", "Tank", JobRegistry.DarkKnight),
            ("c@W", "Healer", JobRegistry.WhiteMage),
            ("d@W", "Healer", JobRegistry.Sage),
            ("e@W", "DPS", JobRegistry.Samurai),
            ("f@W", "DPS", JobRegistry.Ninja),
            ("g@W", "DPS", JobRegistry.Machinist),
            ("h@W", "DPS", JobRegistry.BlackMage));

        Assert.Equal(new[] { "MT", "OT", "H1", "H2", "M1", "M2", "R1", "R2" }.OrderBy(x => x),
            codes.Values.Where(v => v.Length > 0).OrderBy(x => x));
        Assert.Equal("MT", codes["a@W"]);
        Assert.Equal("H1", codes["c@W"]);
        Assert.Equal("R1", codes["g@W"]);
    }

    // Tank order follows BossMod's MainTankPriority (WAR before PLD), not arrival order.
    [Fact]
    public void MainTank_FollowsJobPriority_NotArrivalOrder()
    {
        var codes = Assign(
            ("pld@W", "Tank", JobRegistry.Paladin),
            ("war@W", "Tank", JobRegistry.Warrior));

        Assert.Equal("MT", codes["war@W"]);
        Assert.Equal("OT", codes["pld@W"]);
    }

    // Healer order: WHM, AST, SCH, SGE, as BossMod sorts them.
    [Fact]
    public void HealerOrder_FollowsJobPriority()
    {
        var codes = Assign(
            ("sge@W", "Healer", JobRegistry.Sage),
            ("whm@W", "Healer", JobRegistry.WhiteMage));

        Assert.Equal("H1", codes["whm@W"]);
        Assert.Equal("H2", codes["sge@W"]);
    }

    // Ranged order: MCH, BRD, DNC, then casters.
    [Fact]
    public void RangedOrder_FollowsJobPriority()
    {
        var codes = Assign(
            ("blm@W", "DPS", JobRegistry.BlackMage),
            ("mch@W", "DPS", JobRegistry.Machinist));

        Assert.Equal("R1", codes["mch@W"]);
        Assert.Equal("R2", codes["blm@W"]);
    }

    // Three ranged and one melee: BossMod promotes the lowest-priority ranged into a melee slot.
    [Fact]
    public void ThreeRanged_PromoteTheLowestPriorityIntoMelee()
    {
        var codes = Assign(
            ("sam@W", "DPS", JobRegistry.Samurai),
            ("mch@W", "DPS", JobRegistry.Machinist),
            ("blm@W", "DPS", JobRegistry.BlackMage),
            ("blu@W", "DPS", JobRegistry.BlueMage));

        Assert.Equal("M1", codes["sam@W"]);
        Assert.Equal("M2", codes["blu@W"]);   // lowest ranged priority, promoted
        Assert.Equal("R1", codes["mch@W"]);
        Assert.Equal("R2", codes["blm@W"]);
    }

    // The eight codes have no slot for a third tank.
    [Fact]
    public void AThirdOfAnyFamily_IsLeftUnassigned()
    {
        var codes = Assign(
            ("a@W", "Tank", JobRegistry.Warrior),
            ("b@W", "Tank", JobRegistry.Paladin),
            ("c@W", "Tank", JobRegistry.Gunbreaker));

        Assert.Equal("", codes["c@W"]);
        Assert.Equal(2, codes.Values.Count(v => v.Length > 0));
    }

    [Fact]
    public void AnUnknownJob_GetsNoSlot()
    {
        var codes = PartySlotCode.Assign(new[] { ("a@W", "DPS", 0u, 1ul) });
        Assert.False(codes.TryGetValue("a@W", out var v) && v.Length > 0);
    }

    // Every box computes the codes locally, so observation order must not change them.
    [Fact]
    public void ObservationOrder_DoesNotChangeTheAnswer()
    {
        (string, string, uint, ulong)[] party =
        [
            ("a@W", "Tank", JobRegistry.Warrior, 10ul),
            ("b@W", "Healer", JobRegistry.WhiteMage, 20ul),
            ("c@W", "DPS", JobRegistry.Samurai, 30ul),
            ("d@W", "DPS", JobRegistry.Machinist, 40ul),
        ];

        var forward = PartySlotCode.Assign(party);
        var reversed = PartySlotCode.Assign(party.Reverse());

        Assert.Equal(forward.OrderBy(kv => kv.Key), reversed.OrderBy(kv => kv.Key));
    }
}
