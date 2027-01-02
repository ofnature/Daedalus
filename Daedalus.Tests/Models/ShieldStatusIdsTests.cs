using System.Reflection;
using Daedalus.Data;
using Daedalus.Models;

namespace Daedalus.Tests.Models;

public class ShieldStatusIdsTests
{
    private static uint[] AllIds() => typeof(ShieldStatusIds)
        .GetFields(BindingFlags.Public | BindingFlags.Static)
        .Where(f => f.IsLiteral && f.FieldType == typeof(uint))
        .Select(f => (uint)f.GetRawConstantValue()!)
        .ToArray();

    [Fact]
    public void SurgingTempest_IsNotAShield()
    {
        Assert.DoesNotContain(WARActions.StatusIds.SurgingTempest, AllIds());
    }

    [Fact]
    public void StemTheTide_IsTheWarriorBarrier()
    {
        Assert.Equal(WARActions.StatusIds.StemTheTide, ShieldStatusIds.StemTheTide);
    }
}
