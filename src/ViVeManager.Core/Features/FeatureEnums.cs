namespace ViVeManager.Core.Features;

public enum FeatureStoreKind : uint
{
    Boot = 0,
    Runtime = 1,
}

public enum FeatureEnabledState : uint
{
    Default = 0,
    Disabled = 1,
    Enabled = 2,
}

public enum FeaturePriority : uint
{
    ImageDefault = 0,
    EKB = 1,
    Safeguard = 2,
    ImageDefaultEditionOverride = 3,
    Service = 4,
    Dynamic = 6,
    User = 8,
    Security = 9,
    UserPolicy = 10,
    Test = 12,
    ImageOverride = 15,
}

[Flags]
public enum FeaturePayloadKind : uint
{
    None = 0,
    Resident = 1,
    External = 2,
}

public enum FeatureOperation
{
    Enable,
    Disable,
    Reset,
}

[Flags]
public enum FeatureStoreSelection
{
    None = 0,
    Runtime = 1,
    Boot = 2,
    Both = Runtime | Boot,
}
