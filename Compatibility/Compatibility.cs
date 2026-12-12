using Vintagestory.API.Client;

namespace ZoomMod.Compatibility;

public static class CompatibilityMaster
{
    private static readonly CompatibilityHelper AstraTerraTelescopeBridge = new(
        modId: "astraterra",
        namespaceName: "AstraTerra.Observation",
        className: "TelescopeScopeState",
        propertyName: "IsScoped");

    private static readonly CompatibilityHelper TelescopeModBridge = new(
        modId: "telescopemod",
        namespaceName: "TelescopeMod.UI",
        className: "GuiDialogTelescopeNew",
        propertyName: "IsTelescopeOpen");

    private static readonly CompatibilityHelper GongersTelescopesBridge = new(
        modId: "gongerstelescopes",
        namespaceName: "Telescopes",
        className: "ScopeState",
        propertyName: "Scoped");

    public static void Initialize(ICoreClientAPI api, ZoomConfig config)
    {
        ZoomButtonBridge.Initialize(api);
        if (config.DisableZoomWithCombatOverhaul)
        {
            CombatOverhaulBridge.Initialize(api);
        }
        else
        {
            CombatOverhaulBridge.Reset();
        }
        AstraTerraTelescopeBridge.Initialize(api);
        TelescopeModBridge.Initialize(api);
        GongersTelescopesBridge.Initialize(api);
    }

    public static bool IsAnyActive =>
        ZoomButtonBridge.IsZooming || 
        CombatOverhaulBridge.IsActive ||
        AstraTerraTelescopeBridge.IsActive ||
        TelescopeModBridge.IsActive ||
        GongersTelescopesBridge.IsActive ||
        false;

    public static void Reset()
    {
        ZoomButtonBridge.Reset();
        CombatOverhaulBridge.Reset();
        AstraTerraTelescopeBridge.Reset();
        TelescopeModBridge.Reset();
        GongersTelescopesBridge.Reset();
    }
}