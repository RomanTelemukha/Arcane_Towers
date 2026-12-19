namespace ArcaneTowers
{
    /// <summary>What an entity IS (used when someone looks for a target).</summary>
    public enum TargetKind
    {
        Ground,
        Air,
        Building
    }

    /// <summary>What an attacker CAN hit ("valid target" in the design document).</summary>
    [System.Flags]
    public enum TargetFlags
    {
        None = 0,
        Ground = 1 << 0,
        Air = 1 << 1,
        Buildings = 1 << 2
    }

    public static class TargetRules
    {
        public static bool Allows(this TargetFlags flags, TargetKind kind) => kind switch
        {
            TargetKind.Ground => (flags & TargetFlags.Ground) != 0,
            TargetKind.Air => (flags & TargetFlags.Air) != 0,
            TargetKind.Building => (flags & TargetFlags.Buildings) != 0,
            _ => false
        };
    }
}
