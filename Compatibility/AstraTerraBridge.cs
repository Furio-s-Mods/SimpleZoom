using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace ZoomMod.Compatibility
{
    public static class AstraTerraTelescopeBridge
    {
        private static bool _initialized;
        private static bool _available;
        private static PropertyInfo? _isScopedProp;
        private static FieldInfo? _isScopedBackingField;

        public static void Initialize(ICoreClientAPI api)
        {
            _initialized = true;
            _available = false;
            _isScopedProp = null;
            _isScopedBackingField = null;

            Mod? targetMod = api.ModLoader.GetMod("astraterra");
            ModSystem? activeSystem = targetMod?.Systems.FirstOrDefault();
            if (activeSystem == null) return;

            Assembly asm = activeSystem.GetType().Assembly;
            Type? stateType = null;
            try
            {
                stateType = asm.GetType("AstraTerra.Observation.TelescopeScopeState")
                    ?? asm.GetTypes().FirstOrDefault(t => t.Name == "TelescopeScopeState");
            }
            catch (ReflectionTypeLoadException ex)
            {
                stateType = ex.Types.FirstOrDefault(t => t != null && t.Name == "TelescopeScopeState");
            }
            catch { }

            if (stateType == null) return;

            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            _isScopedProp = stateType.GetProperty("IsScoped", flags);
            if (_isScopedProp == null)
            {
                _isScopedBackingField = stateType.GetField("<IsScoped>k__BackingField", flags)
                    ?? stateType.GetField("IsScoped", flags);
            }

            _available = _isScopedProp != null || _isScopedBackingField != null;
        }

        public static bool IsActive
        {
            get
            {
                if (!_initialized || !_available) return false;

                try
                {
                    object? raw = _isScopedProp != null
                        ? _isScopedProp.GetValue(null)
                        : _isScopedBackingField?.GetValue(null);

                    return raw is bool isScoped && isScoped;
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
            _isScopedProp = null;
            _isScopedBackingField = null;
        }
    }
}