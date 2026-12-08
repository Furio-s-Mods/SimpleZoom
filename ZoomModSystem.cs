using HarmonyLib;
using Vintagestory.API.Client;
using Vintagestory.API.Common;
using Vintagestory.API.MathTools;
using Vintagestory.Client.NoObf;

namespace ZoomMod
{
    public static class ZoomState
    {
        public static float CurrentMag { get; set; } = 1f;

        public static float ApplyFov(float fovRadians)
        {
            if (CurrentMag <= 1.001f) return fovRadians;

            double halfTan = Math.Tan(fovRadians * 0.5) / CurrentMag;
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

        // Smoothstep transition state
        private float _desiredMag = 1f;
        private float _startMag = 1f;
        private float _targetMag = 1f;
        private float _elapsed;
        private float _duration;

        public double RenderOrder => 0.0;
        public int RenderRange => 0;

        public override bool ShouldLoad(EnumAppSide forSide) => forSide == EnumAppSide.Client;

        public override void StartClientSide(ICoreClientAPI api)
        {
            _capi = api;
            _config = ZoomConfig.LoadOrCreate(api);

            api.Input.RegisterHotKey(HotKeyCode, "Zoom", GlKeys.Z, HotkeyType.CharacterControls);
            api.Event.RegisterRenderer(this, EnumRenderStage.Before, ModName);
            api.Event.LeaveWorld += OnLeaveWorld;

            _harmony = new Harmony(HarmonyId);
            _harmony.PatchAll(typeof(SimpleFixedZoomModSystem).Assembly);
        }

        public void OnRenderFrame(float dt, EnumRenderStage stage)
        {
            float clampedDt = GameMath.Clamp(dt, 0f, 0.1f);

            if (_capi?.World?.Player?.Entity == null)
            {
                _toggledOn = false;
                _wasKeyDown = false;
                SetDesiredMag(1f, instant: true);
                UpdateMagnification(clampedDt);
                return;
            }

            bool dialogOpen = _capi.Gui.OpenedGuis.Any(g => g != null && g.IsOpened() && g.DialogType == EnumDialogType.Dialog);
            if (dialogOpen && !_config.AllowZoomWhenDialogOpen)
            {
                _toggledOn = false;
                SetDesiredMag(1f, instant: false);
                UpdateMagnification(clampedDt);
                return;
            }

            int keyIndex = _capi.Input.GetHotKeyByCode(HotKeyCode)?.CurrentMapping.KeyCode ?? (int)GlKeys.Z;
            bool isKeyDown = keyIndex >= 0
                && keyIndex < _capi.Input.KeyboardKeyState.Length
                && _capi.Input.KeyboardKeyState[keyIndex];

            bool justPressed = isKeyDown && !_wasKeyDown;
            _wasKeyDown = isKeyDown;

            bool wantZoom;
            if (_config.Mode == ZoomInputMode.Toggle)
            {
                if (justPressed)
                {
                    _toggledOn = !_toggledOn;
                }
                wantZoom = _toggledOn;
            }
            else
            {
                _toggledOn = false;
                wantZoom = isKeyDown;
            }

            float configuredMag = _config.GetMagnification();
            SetDesiredMag(wantZoom ? configuredMag : 1f, instant: false);
            UpdateMagnification(clampedDt);
        }

        private void SetDesiredMag(float newDesiredMag, bool instant)
        {
            if (instant || !_config.EnableSmoothing)
            {
                _desiredMag = newDesiredMag;
                _startMag = newDesiredMag;
                _targetMag = newDesiredMag;
                _elapsed = 0f;
                _duration = 0f;
                ZoomState.CurrentMag = newDesiredMag;
                return;
            }

            if (Math.Abs(newDesiredMag - _desiredMag) < 0.0001f && Math.Abs(newDesiredMag - _targetMag) < 0.0001f)
            {
                return;
            }

            _desiredMag = newDesiredMag;
            _startMag = ZoomState.CurrentMag;
            _targetMag = newDesiredMag;
            _elapsed = 0f;

            float delta = Math.Abs(_targetMag - _startMag);
            if (delta < 0.0001f)
            {
                _duration = 0.01f;
                return;
            }

            bool isDropping = _targetMag < _startMag;
            if (isDropping)
            {
                // Faster smoothstep on release or dialog interrupt
                float dropScale = GameMath.Clamp(delta / 0.5f, 0.4f, 1.25f);
                _duration = Math.Max(0.01f, _config.ZoomOutSeconds * dropScale);
            }
            else
            {
                // Duration scales with change, capped at ZoomInMaxSeconds
                _duration = GameMath.Clamp(
                    _config.ZoomInBaseSeconds + _config.ZoomInPerMagSeconds * delta,
                    0.01f,
                    _config.ZoomInMaxSeconds
                );
            }
        }

        private void UpdateMagnification(float dt)
        {
            if (!_config.EnableSmoothing || _duration <= 0f)
            {
                ZoomState.CurrentMag = _targetMag;
                return;
            }

            _elapsed += dt;
            float t = GameMath.Clamp(_elapsed / _duration, 0f, 1f);

            // Cubic smoothstep: 3t^2 - 2t^3
            float smoothT = t * t * (3f - 2f * t);
            float nextMag = _startMag + (_targetMag - _startMag) * smoothT;

            if (t >= 1f || Math.Abs(nextMag - _targetMag) < 0.0005f)
            {
                ZoomState.CurrentMag = _targetMag;
            }
            else
            {
                ZoomState.CurrentMag = nextMag;
            }
        }

        private void OnLeaveWorld()
        {
            _toggledOn = false;
            _wasKeyDown = false;
            SetDesiredMag(1f, instant: true);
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