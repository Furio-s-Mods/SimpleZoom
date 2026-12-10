using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace ZoomMod.Compatibility
{
    public static class GongersTelescopesBridge
    {
        private const string ModId = "gongerstelescopes";

        private static bool _initialized;
        private static bool _available;
        private static PropertyInfo? _scopedProp;

        public static void Initialize(ICoreClientAPI api)
        {
            _initialized = true;
            _available = false;
            _scopedProp = null;

            Mod? targetMod = api.ModLoader.GetMod(ModId);
            ModSystem? activeSystem = targetMod?.Systems.FirstOrDefault();
            if (activeSystem == null) return;

            Assembly asm = activeSystem.GetType().Assembly;
            Type? stateType = null;
            try
            {
                stateType = asm.GetType("Telescopes.ScopeState")
                    ?? asm.GetTypes().FirstOrDefault(t => t.Name == "ScopeState");
            }
            catch (ReflectionTypeLoadException ex)
            {
                stateType = ex.Types.FirstOrDefault(t => t != null && t.Name == "ScopeState");
            }
            catch { }

            if (stateType == null) return;

            const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
            _scopedProp = stateType.GetProperty("Scoped", flags);
            _available = _scopedProp != null;
        }

        public static bool IsActive
        {
            get
            {
                if (!_initialized || !_available) return false;

                try
                {
                    object? raw = _scopedProp?.GetValue(null);
                    return raw is bool scoped && scoped;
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
            _scopedProp = null;
        }
    }
}