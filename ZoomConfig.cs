using Newtonsoft.Json;
using Vintagestory.API.Common;
using Vintagestory.API.Config;
using Vintagestory.API.Datastructures;
using Vintagestory.API.MathTools;

namespace ZoomMod;

public enum ZoomInputMode
{
    Hold,
    Toggle
}

public class ZoomConfig
{
    public const string FileName = $"{SimpleZoomModSystem.ModName}.json";
    public const int CurrentVersion = 1;
    public const float DefaultZoomValue = 150f;

    private static readonly string[] SerializedKeys =
    [
        nameof(ConfigVersion),
        nameof(Mode),
        nameof(ModeDescription),
        nameof(ZoomPercent),
        nameof(AllowZoomWhenDialogOpen),
        nameof(EnableSmoothing),
        nameof(EnableSensitivityReduction),
        nameof(DisableZoomWithCombatOverhaul)
    ];

    public int ConfigVersion { get; set; } = CurrentVersion;

    /// <summary>
    /// "Hold" - 0 zooms while the key is held down; "Toggle" - 1 flips zoom on key press.
    /// </summary>
    public ZoomInputMode Mode { get; set; } = ZoomInputMode.Hold;
    public string ModeDescription { get; set; } = "Hold or Toggle (0 = Hold, 1 = Toggle)";

    /// <summary>
    /// Magnification increase in percent (e.g. 50 = +50% / 1.5x magnification).
    /// </summary>
    public float ZoomPercent { get; set; } = DefaultZoomValue;

    /// <summary>
    /// Whether zooming is allowed while a Dialog window is open.
    /// </summary>
    public bool AllowZoomWhenDialogOpen { get; set; } = false;

    /// <summary>
    /// Whether hiding GUIs/HUDs while zoomed in.
    /// </summary>
    // public bool HideGuisWhileZooming { get; set; } = false;

    /// <summary>
    /// Enables smoothstep transitions between normal view and zoomed magnification.
    /// </summary>
    public bool EnableSmoothing { get; set; } = true;

    /// <summary>
    /// Enables mouse sensitivity reduction proportional to magnification while zoomed in.
    /// </summary>
    public bool EnableSensitivityReduction { get; set; } = true;

    /// <summary>
    /// Prevent additional zoom while using CombatOverhaul ranged weapons.
    /// </summary>
    public bool DisableZoomWithCombatOverhaul { get; set; } = false;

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
        float clampedPercent = float.IsFinite(ZoomPercent)
            ? GameMath.Clamp(ZoomPercent, 0f, 1900f)
            : DefaultZoomValue;
        return 1f + (clampedPercent / 100f);
    }

    public static ZoomConfig LoadAndValidate(ICoreAPI api, string filename = FileName)
    {
        string configPath = Path.Combine(GamePaths.ModConfig, filename);
        string badConfigPath = configPath + ".bad";

        try
        {
            JsonObject rawJson = api.LoadModConfig(filename);

            // CASE 1: file not found
            if (rawJson == null)
            {
                ZoomConfig newConfig = new();
                api.StoreModConfig(newConfig, filename);
                return newConfig;
            }

            // CASE 2: found valid json
            ZoomConfig loadedConfig;
            bool wasUpgraded = false;
            int version = rawJson.KeyExists(nameof(ConfigVersion))
                ? rawJson[nameof(ConfigVersion)].AsInt(0)
                : 0;

            if (version < CurrentVersion)
            {
                loadedConfig = UpgradeFromOlderVersion(rawJson, version);
                wasUpgraded = true;
            }
            else
            {
                var tmpConfig = rawJson.AsObject<ZoomConfig>() ?? throw new InvalidDataException();
                loadedConfig = tmpConfig;
                if (version > CurrentVersion)
                {
                    loadedConfig.ConfigVersion = CurrentVersion;
                    wasUpgraded = true;
                }
            }

            bool hasMissingKeys = HasMissingSerializedKeys(rawJson);
            bool wasSanitized = loadedConfig.ValidateAndSanitize();

            if (wasUpgraded || wasSanitized || hasMissingKeys)
            {
                api.StoreModConfig(loadedConfig, filename);
                if (wasSanitized)
                {
                    api.Logger.Warning($"[{filename}] Invalid config values were sanitized and saved.");
                }
            }

            return loadedConfig;
        }
        catch (Exception ex)
        {
            // CASE 3: can't read json file (corrupted syntax or invalid enum/type)
            api.Logger.Error("=========================================================");
            api.Logger.Error($"[{SimpleZoomModSystem.ModName}] CRITICAL: The file {filename} is corrupted and cannot be read!");
            api.Logger.Error($"[{SimpleZoomModSystem.ModName}] Error: {ex.Message}");
            api.Logger.Error($"[{SimpleZoomModSystem.ModName}] The broken file will be renamed to .bad and a fresh one will be created.");
            api.Logger.Error("=========================================================");

            try
            {
                if (File.Exists(configPath))
                {
                    if (File.Exists(badConfigPath)) File.Delete(badConfigPath);
                    File.Move(configPath, badConfigPath);
                }
            }
            catch (Exception fileEx)
            {
                api.Logger.Error($"[{SimpleZoomModSystem.ModName}] Failed to rename broken config: {fileEx.Message}");
            }

            ZoomConfig fallbackConfig = new();
            api.StoreModConfig(fallbackConfig, filename);
            return fallbackConfig;
        }
    }

    private static bool HasMissingSerializedKeys(JsonObject rawJson)
    {
        foreach (string key in SerializedKeys)
        {
            if (!rawJson.KeyExists(key))
            {
                return true;
            }
        }

        return false;
    }

    private static ZoomConfig UpgradeFromOlderVersion(JsonObject oldJson, int oldVersion)
    {
        // Deserialize matching fields automatically, then override/migrate specific keys as needed
        ZoomConfig migrated = oldJson.AsObject<ZoomConfig>() ?? new ZoomConfig();

        // Example for future v2 migration:
        // if (oldVersion < 2)
        // {
        //     migrated.NewSetting = oldJson["OldSetting"].AsBool(migrated.NewSetting);
        // }

        migrated.ConfigVersion = CurrentVersion;
        return migrated;
    }

    private bool ValidateAndSanitize()
    {
        bool wasModified = false;

        if (!Enum.IsDefined(Mode))
        {
            Mode = ZoomInputMode.Hold;
            wasModified = true;
        }

        if (!float.IsFinite(ZoomPercent))
        {
            ZoomPercent = DefaultZoomValue;
            wasModified = true;
        }
        else
        {
            float clamped = GameMath.Clamp(ZoomPercent, 0f, 1900f);
            if (Math.Abs(clamped - ZoomPercent) > 0.0001f)
            {
                ZoomPercent = clamped;
                wasModified = true;
            }
        }

        return wasModified;
    }
}