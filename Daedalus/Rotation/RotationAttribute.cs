using System;

namespace Daedalus.Rotation;

/// <summary>Marks a rotation class for discovery by RotationFactory.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false, AllowMultiple = false)]
public sealed class RotationAttribute : Attribute
{
    public string Name { get; }

    public uint[] JobIds { get; }

    public RotationRole Role { get; set; } = RotationRole.Unknown;

    public bool EnabledByDefault { get; set; } = true;

    public RotationAttribute(string name, params uint[] jobIds)
    {
        Name = name;
        JobIds = jobIds;
    }
}

public enum RotationRole
{
    Unknown = 0,
    Tank = 1,
    Healer = 2,
    MeleeDps = 3,
    RangedDps = 4,
    Caster = 5
}
