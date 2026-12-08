using System;
using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;

namespace ZoomMod
{
    public static class ZoomState
    {
        public static bool Active { get; set; }
        public const float Mag = 1.2f;

        public static float ApplyFov(float fovRadians)
        {
            if (!Active) return fovRadians;

            double halfTan = Math.Tan(fovRadians * 0.5) / Mag;
            return (float)(2.0 * Math.Atan(halfTan));
        }
    }

    [HarmonyPatch(typeof(ClientMain), "Set3DProjection", new Type[] { typeof(float), typeof(float) })]
    public static class Set3DProjectionPatch
    {
        public static void Prefix(ref float __1)
        {
            __1 = ZoomState.ApplyFov(__1);
        }
    }

    public class SimpleFixedZoomModSystem : ModSystem
    {
        private const string HarmonyId = "simplefixedzoom.client";

        private ICoreClientAPI? _capi;
        private Harmony? _harmony;

        public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Client;

        public override void StartClientSide(ICoreClientAPI api)
        {
            _capi = api;

            api.Input.RegisterHotKey("simplefixedzoom-toggle", "Zoom +20%", GlKeys.Z, HotkeyType.CharacterControls);
            api.Input.SetHotKeyHandler("simplefixedzoom-toggle", OnToggle);
            api.Event.LeaveWorld += OnLeaveWorld;

            _harmony = new Harmony(HarmonyId);
            _harmony.PatchAll(typeof(SimpleFixedZoomModSystem).Assembly);
        }

        private bool OnToggle(KeyCombination comb)
        {
            ZoomState.Active = !ZoomState.Active;
            return true;
        }

        private void OnLeaveWorld()
        {
            ZoomState.Active = false;
        }

        public override void Dispose()
        {
            _harmony?.UnpatchAll(HarmonyId);
            _capi?.Event.LeaveWorld -= OnLeaveWorld;
            ZoomState.Active = false;
            base.Dispose();
        }
    }
}