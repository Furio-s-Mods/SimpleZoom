using Vintagestory.API.Client;

namespace ZoomMod.Compatibility;

public static class CompatibilityHelper
{
    public static void Initialize(ICoreClientAPI api)
    {
        ZoomButtonBridge.Initialize(api);
        AstraTerraTelescopeBridge.Initialize(api);
        TelescopeModBridge.Initialize(api);
        GongersTelescopesBridge.Initialize(api);
    }

    public static bool IsAnyActive =>
        ZoomButtonBridge.IsZooming || 
        AstraTerraTelescopeBridge.IsActive ||
        TelescopeModBridge.IsActive ||
        GongersTelescopesBridge.IsActive ||
        false;

    public static void Reset()
    {
        ZoomButtonBridge.Reset();
        AstraTerraTelescopeBridge.Reset();
        TelescopeModBridge.Reset();
        GongersTelescopesBridge.Reset();
    }
}