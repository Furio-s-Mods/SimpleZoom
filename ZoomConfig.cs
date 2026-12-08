using System.Text.Json.Serialization;
using Vintagestory.API.Client;
using Vintagestory.API.MathTools;

namespace ZoomMod
{
    public enum ZoomInputMode
    {
        Hold,
        Toggle
    }

    public class ZoomConfig
    {
        public const string fileName = "simplefixedzoom.json";

        /// <summary>
        /// "Hold" - 0 zooms while the key is held down; "Toggle" - 1 flips zoom on key press.
        /// </summary>
        public ZoomInputMode Mode { get; set; } = ZoomInputMode.Hold;

        /// <summary>
        /// Magnification increase in percent (e.g. 20 = +20% / 1.2x magnification).
        /// </summary>
        public float ZoomPercent { get; set; } = 20f;

        /// <summary>
        /// Whether zooming is allowed while a Dialog window is open.
        /// </summary>
        public bool AllowZoomWhenDialogOpen { get; set; } = false;

        /// <summary>
        /// Whether hiding GUIs/HUDs while zoomed in.
        /// </summary>
        public bool HideGuisWhileZooming { get; set; } = false;

        /// <summary>
        /// Enables smoothstep transitions between normal view and zoomed magnification.
        /// </summary>
        public bool EnableSmoothing { get; set; } = true;

        /// <summary>
        /// Base transition duration in seconds when zooming in.
        /// </summary>
        [JsonIgnore]
        public float ZoomInBaseSeconds { get; set; } = 0.10f;

        /// <summary>
        /// Additional seconds added per 1.0x of magnification change when zooming in.
        /// </summary>
        [JsonIgnore]
        public float ZoomInPerMagSeconds { get; set; } = 0.08f;

        /// <summary>
        /// Maximum zoom-in transition duration in seconds (prevents slow ramps at high zoom %).
        /// </summary>
        [JsonIgnore]
        public float ZoomInMaxSeconds { get; set; } = 0.35f;

        /// <summary>
        /// Faster transition duration in seconds when dropping back to 1.0x (release or dialog interrupt).
        /// </summary>
        [JsonIgnore]
        public float ZoomOutSeconds { get; set; } = 0.07f;

        public float GetMagnification()
        {
            float clampedPercent = GameMath.Clamp(ZoomPercent, 0f, 1900f);
            return 1f + (clampedPercent / 100f);
        }

        public static ZoomConfig LoadOrCreate(ICoreClientAPI api)
        {
            ZoomConfig? config;

            try
            {
                config = api.LoadModConfig<ZoomConfig>(fileName);
            }
            catch
            {
                config = null;
            }

            config ??= new();

            api.StoreModConfig(config, fileName);
            return config;
        }
    }
}