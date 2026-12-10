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

    public static void Prefix(ClientMain __instance, out LookSpeedState __state)
    {
        __state = default;
        if (__instance == null || CompatibilityHelper.IsAnyActive)
            return;

        float scale = ZoomState.GetSensitivityScale();
        if (scale >= 0.999f)
            return;

        ref float rotationSpeed = ref RotationSpeedRef(__instance);
        float original = rotationSpeed;
        __state = new LookSpeedState(original, modified: true);
        rotationSpeed = MathF.Max(original * scale, 0.05f);
    }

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