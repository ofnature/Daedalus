using Daedalus.Data;
using Daedalus.Rotation.Common.Helpers;

namespace Daedalus.Tests.Rotation.Common.Helpers;

public class HealerPartyHelperTranscendentTests
{
    private abstract class IdProbe : HealerPartyHelper
    {
        protected IdProbe() : base(null!, null!, null!, null!) { }
        public static ushort Transcendent => TranscendentStatusId;
    }

    [Fact]
    public void TranscendentStatusId_IsThePostRaiseInvulnerability()
    {
        Assert.Contains((uint)IdProbe.Transcendent, FFXIVConstants.PostReviveInvulnerabilityStatusIds);
    }

    [Fact]
    public void TranscendentStatusId_IsNotTheBossStun()
    {
        Assert.NotEqual(2656, IdProbe.Transcendent);
    }
}
