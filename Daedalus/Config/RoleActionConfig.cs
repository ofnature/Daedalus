using System;

namespace Daedalus.Config;

public sealed class RoleActionConfig
{
    public bool EnableEsuna { get; set; } = true;

    /// <summary>
    /// Lowest debuff priority to cleanse: 0 lethal only (Doom, Throttle), 1 adds Vulnerability Up,
    /// 2 adds Paralysis, Silence, Pacification, 3 all dispellable debuffs.
    /// </summary>
    private int _esunaPriorityThreshold = 2;
    public int EsunaPriorityThreshold
    {
        get => _esunaPriorityThreshold;
        set => _esunaPriorityThreshold = Math.Clamp(value, 0, 3);
    }

    public bool EnableSurecast { get; set; } = false;

    /// <summary>0 manual only, 1 on cooldown in combat.</summary>
    private int _surecastMode = 0;
    public int SurecastMode
    {
        get => _surecastMode;
        set => _surecastMode = Math.Clamp(value, 0, 1);
    }

    public bool EnableRescue { get; set; } = false;

    /// <summary>0 manual only; automatic Rescue is not implemented.</summary>
    private int _rescueMode = 0;
    public int RescueMode
    {
        get => _rescueMode;
        set => _rescueMode = Math.Clamp(value, 0, 0);
    }
}
