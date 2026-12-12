using Vintagestory.API.MathTools;
using ZoomMod.Compatibility;

namespace ZoomMod;

public static class ZoomState
{
    public const float UnzoomedMag = 1f;
    private const float MagEpsilon = 0.0001f;
    private const float SettleEpsilon = 0.0005f;
    private static float _startMag = UnzoomedMag;
    private static float _targetMag = UnzoomedMag;
    private static float _elapsed;
    private static float _duration;
    private static bool _toggledOn;
    private static bool _wasKeyDown;


    public static ZoomConfig Config { get; private set; } = new();
    public static float CurrentMag { get; private set; } = UnzoomedMag;
    public static bool IsZoomed => CurrentMag > UnzoomedMag + MagEpsilon;
    public static bool IsTransitioning => _duration > 0f && _elapsed < _duration;

    public static void Init(ZoomConfig c)
    {
        Config = c;
        Reset();
    }
    
    public static void Reset()
    {
        _toggledOn = false;
        _wasKeyDown = false;
        _startMag = UnzoomedMag;
        _targetMag = UnzoomedMag;
        _elapsed = 0f;
        _duration = 0f;
        CurrentMag = UnzoomedMag;
    }

    private static void SetTarget(float desiredMag, bool instant = false)
    {
        float clampedTarget = Math.Max(UnzoomedMag, desiredMag);

        if (instant || !Config.EnableSmoothing)
        {
            _startMag = clampedTarget;
            _targetMag = clampedTarget;
            _elapsed = 0f;
            _duration = 0f;
            CurrentMag = clampedTarget;
            return;
        }

        if (Math.Abs(clampedTarget - _targetMag) < MagEpsilon)
            return;

        _startMag = CurrentMag;
        _targetMag = clampedTarget;
        _elapsed = 0f;

        float delta = Math.Abs(_targetMag - _startMag);
        if (delta < MagEpsilon)
        {
            _duration = 0f;
            CurrentMag = _targetMag;
            return;
        }

        if (_targetMag < _startMag)
        {
            float dropScale = GameMath.Clamp(delta / 0.5f, 0.4f, 1.25f);
            _duration = Math.Max(0.01f, Config.ZoomOutSeconds * dropScale);
        }
        else
        {
            _duration = GameMath.Clamp(
                Config.ZoomInBaseSeconds + Config.ZoomInPerMagSeconds * delta,
                0.01f,
                Config.ZoomInMaxSeconds
            );
        }
    }

    private static void Tick(float dt)
    {
        if (!Config.EnableSmoothing || _duration <= 0f)
        {
            CurrentMag = _targetMag;
            _duration = 0f;
            return;
        }

        _elapsed += Math.Max(0f, dt);
        float t = GameMath.Clamp(_elapsed / _duration, 0f, 1f);

        // Cubic smoothstep: 3t^2 - 2t^3
        float smoothT = t * t * (3f - 2f * t);
        float nextMag = _startMag + (_targetMag - _startMag) * smoothT;

        if (t >= 1f || Math.Abs(nextMag - _targetMag) < SettleEpsilon)
        {
            CurrentMag = _targetMag;
            _elapsed = _duration;
            _duration = 0f;
        }
        else
        {
            CurrentMag = nextMag;
        }
    }

    public static float GetSensitivityScale()
    {
        if (!Config.EnableSensitivityReduction || !IsZoomed)
            return UnzoomedMag;

        return UnzoomedMag / CurrentMag;
    }

    public static float ApplyFov(float fovRadians)
    {
        if (CurrentMag <= 1.001f || CompatibilityMaster.IsAnyActive)
            return fovRadians;

        double halfTan = Math.Tan(fovRadians * 0.5) / CurrentMag;
        return (float)(2.0 * Math.Atan(halfTan));
    }

    public static void UpdateFrame(float dt, bool dialogOpen, bool isKeyDown)
    {
        bool blockedByDialog = dialogOpen && !Config.AllowZoomWhenDialogOpen;
        bool blockedByExternal = CompatibilityMaster.IsAnyActive;

        if (blockedByDialog)
        {
            _toggledOn = false;
            _wasKeyDown = isKeyDown;
            SetTarget(UnzoomedMag, instant: false);
            Tick(dt);
            return;
        }
        if (blockedByExternal)
        {
            _toggledOn = false;
            _wasKeyDown = isKeyDown;
            SetTarget(UnzoomedMag, instant: false);
            Tick(dt);
            return;
        }

        bool justPressed = isKeyDown && !_wasKeyDown;
        _wasKeyDown = isKeyDown;

        bool wantZoom;
        if (Config.Mode == ZoomInputMode.Toggle)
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

        float targetMag = wantZoom ? Config.GetMagnification() : UnzoomedMag;
        SetTarget(targetMag, instant: false);
        Tick(dt);
    }
}