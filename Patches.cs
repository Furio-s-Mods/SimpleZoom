using HarmonyLib;
using Vintagestory.Client.NoObf;
using ZoomMod.Compatibility;

namespace ZoomMod;

public readonly struct LookSpeedState(float originalSpeed, bool modified)
{
    public readonly float OriginalSpeed = originalSpeed;
    public readonly bool Modified = modified;
}

[HarmonyPatch(typeof(ClientMain), nameof(ClientMain.UpdateCameraYawPitch), [typeof(float)])]
public static class LookSpeedPatch
{
    private static readonly AccessTools.FieldRef<ClientMain, float> RotationSpeedRef =
        AccessTools.FieldRefAccess<ClientMain, float>("rotationspeed");

    private static float? _activeBaselineSpeed;

    public static void Reset()
    {
        _activeBaselineSpeed = null;
    }

    [HarmonyPriority(Priority.High)]
    public static void Prefix(ClientMain __instance, out LookSpeedState __state)
    {
        __state = default;
        if (__instance == null)
            return;

        ref float rotationSpeed = ref RotationSpeedRef(__instance);
        float current = rotationSpeed;

        bool shouldZoom = !CompatibilityMaster.IsAnyActive && ZoomState.GetSensitivityScale() < 0.999f;
        if (!shouldZoom)
        {
            if (_activeBaselineSpeed.HasValue)
            {
                rotationSpeed = _activeBaselineSpeed.Value;
                _activeBaselineSpeed = null;
            }
            return;
        }

        float baseline = _activeBaselineSpeed ?? current;
        _activeBaselineSpeed = baseline;

        float scale = ZoomState.GetSensitivityScale();
        __state = new LookSpeedState(baseline, modified: true);
        rotationSpeed = MathF.Max(baseline * scale, 0.05f);
    }

    [HarmonyPriority(Priority.Low)]
    public static void Postfix(ClientMain __instance, in LookSpeedState __state)
    {
        if (!__state.Modified || __instance == null)
            return;

        RotationSpeedRef(__instance) = __state.OriginalSpeed;
    }
}

[HarmonyPatch(typeof(ClientMain), nameof(ClientMain.Set3DProjection), [typeof(float), typeof(float)])]
public static class Set3DProjectionPatch
{
    public static void Prefix(ref float __1)
    {
        __1 = ZoomState.ApplyFov(__1);
    }
}