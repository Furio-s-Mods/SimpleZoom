# SimpleZoom

A simple client-side C# code mod for **Vintage Story** that enables smooth zoom functionality without touching client settings.

---

## Features

* **Compatibility-Focused:** Detects active zoom and telescope states from supported third-party mods and yields when needed to prevent conflicts.
* **No Client Settings Manipulation:** Applies FOV and look-sensitivity adjustments directly during gameplay rather than overwriting your saved client settings.
* **Safe Config Handling:** Automatically creates, migrates, and sanitizes the config file, backing up corrupted files with a `.bad` extension before generating a clean replacement.

## Compatibility

SimpleZoom uses explicit compatibility bridges to avoid fighting other zoom or optical mods. When a supported external zoom or telescope is actively in use, SimpleZoom yields so camera zoom and look-sensitivity controls do not collide.

### Tested / Supported Integrations

* **Zoom Button - Reborn:** Yields when Zoom Button is actively zooming.
* **AstraTerra:** Yields while scoped/using an AstraTerra telescope.
* **Furio's Telescope:** Yields while scoped/using a TelescopeMod optic.
* **Telescopes & Sunglasses:** Yields while actively scoped.
* **CombatOverhaulLibForked:** Option to yields while using modded ranged weapons for balance reasons.

---

## Configuration

On first launch, a configuration file is generated in the `ModConfig` directory (`simplezoom.json` / `<ModName>.json`). 
Automatic file upgrade for new versions, obsolete files are kept with .bad extension.

### Main Parameters

* `ConfigVersion`: Internal config schema version used for automatic upgrades.
* `Mode`: (`Hold` or `Toggle`; default: `Hold`) Zoom while holding the key (`Hold`) or flip zoom state on key press (`Toggle`).
* `ZoomPercent`: (Default: `150`) Magnification increase in percent.
* `AllowZoomWhenDialogOpen`: (Default: `false`) Allows zooming while a GUI dialog window is open.
* `EnableSmoothing`: (Default: `true`) Enables smoothstep transitions when zooming in, with a faster transition back out.
* `EnableSensitivityReduction`: (Default: `true`) Scales camera look speed while zoomed in so aiming stays controlled.
* `DisableZoomWithCombatOverhaul`: (Default: `false`) Prevent additional zoom while using CombatOverhaul ranged weapons.

### How To Use

* [See the Vintage Story Mod DB page](https://mods.vintagestory.at/show/mod/84901)

---

## Contribution & Development

Want to contribute code or compile this mod locally? Please review the central [Contributing Guidelines](https://github.com/Furio-s-Mods/.github/blob/main/CONTRIBUTING.md) for environment setup and path management instructions.

## Acknowledgements

* **[Anego Studios](https://anegostudios.com)** — Vintage Story developers and API.
* **GongerNonger** — For the original patch implementation in his [Telescopes & Sunglasses](https://mods.vintagestory.at/gongerstelescopes) mod.
* Image from: https://github.com/q2apro/keyboard-keys-speedflips with License: Public Domain

## License

[MIT License](LICENSE)

---