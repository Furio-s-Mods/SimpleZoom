using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using ZoomMod.Compatibility;

namespace ZoomMod
{
    public class SimpleZoomModSystem : ModSystem, IRenderer
    {
        public const string ModName = "simplezoom";
        private const string HarmonyId = $"{ModName}.client";
        private const string HotKeyCode = $"{ModName}-key";

        private ICoreClientAPI? _capi;
        private Harmony? _harmony;

        public double RenderOrder => 0.0;
        public int RenderRange => 0;

        public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Client;

        public override void StartClientSide(ICoreClientAPI api)
        {
            _capi = api;
            ZoomState.Init(ZoomConfig.LoadAndValidate(api));
            CompatibilityMaster.Initialize(api, ZoomState.Config);

            api.Input.RegisterHotKey(HotKeyCode, "Zoom", GlKeys.Z, HotkeyType.CharacterControls);
            api.Event.RegisterRenderer(this, EnumRenderStage.Before, ModName);
            api.Event.LeaveWorld += OnLeaveWorld;

            _harmony = new Harmony(HarmonyId);
            _harmony.PatchAll(typeof(SimpleZoomModSystem).Assembly);
        }

        public void OnRenderFrame(float dt, EnumRenderStage stage)
        {
            float clampedDt = GameMath.Clamp(dt, 0f, 0.1f);

            if (_capi?.World?.Player?.Entity == null)
            {
                ZoomState.Reset();
                return;
            }

            bool dialogOpen = _capi.Gui.OpenedGuis.Any(g => g != null && g.IsOpened() && g.DialogType == EnumDialogType.Dialog);
            int keyIndex = _capi.Input.GetHotKeyByCode(HotKeyCode)?.CurrentMapping.KeyCode ?? (int)GlKeys.Z;
            bool isKeyDown = keyIndex >= 0
                && keyIndex < _capi.Input.KeyboardKeyState.Length
                && _capi.Input.KeyboardKeyState[keyIndex];

            ZoomState.UpdateFrame(clampedDt, dialogOpen, isKeyDown);
        }

        private void OnLeaveWorld()
        {
            CompatibilityMaster.Reset();
            ZoomState.Reset();
            LookSpeedPatch.Reset();
        }

        public override void Dispose()
        {
            _harmony?.UnpatchAll(HarmonyId);
            if (_capi != null)
            {
                _capi.Event.UnregisterRenderer(this, EnumRenderStage.Before);
                _capi.Event.LeaveWorld -= OnLeaveWorld;
            }
            base.Dispose();
        }
    }
}