using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.Client.NoObf;

namespace ZoomMod
{
    public static class ZoomState
    {
        public static bool Active { get; set; }
        public static float Mag { get; set; } = 1.2f;

        public static float ApplyFov(float fovRadians)
        {
            if (!Active || Mag <= 1.001f) return fovRadians;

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

    public class SimpleFixedZoomModSystem : ModSystem, IRenderer
    {
        private const string ModName = "simplefixedzoom";
        private const string HarmonyId = $"{ModName}.client";
        private const string HotKeyCode = "simplezoom-key";

        private ICoreClientAPI? _capi;
        private Harmony? _harmony;
        private ZoomConfig _config = new();
        private bool _toggledOn;
        private bool _wasKeyDown;

        public double RenderOrder => 0.0;
        public int RenderRange => 0;

        public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Client;

        public override void StartClientSide(ICoreClientAPI api)
        {
            _capi = api;
            _config = ZoomConfig.LoadOrCreate(api);
            ZoomState.Mag = _config.GetMagnification();

            api.Input.RegisterHotKey(HotKeyCode, "Zoom", GlKeys.Z, HotkeyType.CharacterControls);
            api.Event.RegisterRenderer(this, EnumRenderStage.Before, ModName);
            api.Event.LeaveWorld += OnLeaveWorld;

            _harmony = new Harmony(HarmonyId);
            _harmony.PatchAll(typeof(SimpleFixedZoomModSystem).Assembly);
        }

        public void OnRenderFrame(float dt, EnumRenderStage stage)
        {
            ZoomState.Mag = _config.GetMagnification();

            if (_capi?.World?.Player?.Entity == null)
            {
                _toggledOn = false;
                _wasKeyDown = false;
                ZoomState.Active = false;
                return;
            }

            bool dialogOpen = _capi.Gui.OpenedGuis.Any(g => g != null && g.IsOpened() && g.DialogType == EnumDialogType.Dialog);
            if (dialogOpen && !_config.AllowZoomWhenDialogOpen)
            {
                _toggledOn = false;
                ZoomState.Active = false;
                return;
            }

            int keyIndex = _capi.Input.GetHotKeyByCode(HotKeyCode)?.CurrentMapping.KeyCode ?? (int)GlKeys.Z;
            bool isKeyDown = keyIndex >= 0
                && keyIndex < _capi.Input.KeyboardKeyState.Length
                && _capi.Input.KeyboardKeyState[keyIndex];

            bool justPressed = isKeyDown && !_wasKeyDown;
            _wasKeyDown = isKeyDown;

            if (_config.Mode == ZoomInputMode.Toggle)
            {
                if (justPressed)
                {
                    _toggledOn = !_toggledOn;
                }
                ZoomState.Active = _toggledOn;
            }
            else
            {
                _toggledOn = false;
                ZoomState.Active = isKeyDown;
            }

            // Future hook point:
            // if (_config.HideGuisWhileZooming && ZoomState.Active) { ... }
        }

        private void OnLeaveWorld()
        {
            _toggledOn = false;
            _wasKeyDown = false;
            ZoomState.Active = false;
        }

        public override void Dispose()
        {
            _harmony?.UnpatchAll(HarmonyId);
            if (_capi != null)
            {
                _capi.Event.UnregisterRenderer(this, EnumRenderStage.Before);
                _capi.Event.LeaveWorld -= OnLeaveWorld;
            }
            ZoomState.Active = false;
            base.Dispose();
        }
    }
}