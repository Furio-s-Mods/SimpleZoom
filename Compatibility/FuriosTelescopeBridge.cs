using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace ZoomMod.Compatibility
{
    public static class TelescopeModBridge
    {
        private static bool _initialized;
        private static bool _available;
        private static PropertyInfo? _isTelescopeOpenProp;
        private static FieldInfo? _isTelescopeOpenBackingField;

        public static void Initialize(ICoreClientAPI api)
        {
            _initialized = true;
            _available = false;
            _isTelescopeOpenProp = null;
            _isTelescopeOpenBackingField = null;

            Mod? targetMod = api.ModLoader.GetMod("telescopemod");
            ModSystem? activeSystem = targetMod?.Systems.FirstOrDefault();
            if (activeSystem == null) return;

            Assembly asm = activeSystem.GetType().Assembly;
            Type? dialogType = null;
            try
            {
                dialogType = asm.GetType("TelescopeMod.UI.GuiDialogTelescopeNew")
                    ?? asm.GetTypes().FirstOrDefault(t => t.Name == "GuiDialogTelescopeNew");
            }
            catch (ReflectionTypeLoadException ex)
            {
                dialogType = ex.Types.FirstOrDefault(t => t != null && t.Name == "GuiDialogTelescopeNew");
            }
            catch { }

            if (dialogType == null) return;

            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            _isTelescopeOpenProp = dialogType.GetProperty("IsTelescopeOpen", flags);
            if (_isTelescopeOpenProp == null)
            {
                _isTelescopeOpenBackingField = dialogType.GetField("<IsTelescopeOpen>k__BackingField", flags)
                    ?? dialogType.GetField("IsTelescopeOpen", flags);
            }

            _available = _isTelescopeOpenProp != null || _isTelescopeOpenBackingField != null;
        }

        public static bool IsActive
        {
            get
            {
                if (!_initialized || !_available) return false;

                try
                {
                    object? raw = _isTelescopeOpenProp != null
                        ? _isTelescopeOpenProp.GetValue(null)
                        : _isTelescopeOpenBackingField?.GetValue(null);

                    return raw is bool isOpen && isOpen;
                }
                catch
                {
                    return false;
                }
            }
        }

        public static void Reset()
        {
            _initialized = false;
            _available = false;
            _isTelescopeOpenProp = null;
            _isTelescopeOpenBackingField = null;
        }
    }
}