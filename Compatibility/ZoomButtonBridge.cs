using Vintagestory.API.Client;

namespace ZoomMod.Compatibility;

public static class ZoomButtonBridge
{
    private const string CacheKeyZoomState = "zoombutton:zoomstate";
    private static ICoreClientAPI? _capi;

    public static void Initialize(ICoreClientAPI api)
    {
        _capi = api;
    }

    public static float ZoomState =>
        _capi?.ObjectCache.TryGetValue(CacheKeyZoomState, out object? rawState) == true &&
        rawState is float zoomState
            ? zoomState
            : 0f;

    public static bool IsZooming => ZoomState > 0f;

    public static void Reset()
    {
        _capi = null;
    }
}