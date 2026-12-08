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

            if (config == null)
            {
                config = new ZoomConfig();
                api.StoreModConfig(config, fileName);
            }
            else
            {
                api.StoreModConfig(config, fileName);
            }

            return config;
        }
    }
}