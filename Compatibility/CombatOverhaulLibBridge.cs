using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace ZoomMod.Compatibility;

public static class CombatOverhaulBridge
{
    private const string ModId = "overhaulliblegacycompat";
    private const string ClassName = "ClientAimingSystem";
    private const string FullTypeName = $"CombatOverhaul.RangedSystems.Aiming.{ClassName}";
    private const string PropertyName = "Aiming";

    private static bool _checkedMod;
    private static Func<bool>? _getIsAiming;

    public static void Initialize(ICoreClientAPI api)
    {
        Reset();
        _checkedMod = true;

        if (!api.ModLoader.IsModEnabled(ModId)) return;

        _getIsAiming = ResolveGetter(api);
    }

    public static bool IsActive
    {
        get
        {
            if (!_checkedMod || _getIsAiming == null) return false;

            try
            {
                return _getIsAiming();
            }
            catch
            {
                Reset();
                return false;
            }
        }
    }

    private static Func<bool>? ResolveGetter(ICoreClientAPI api)
    {
        Mod? targetMod = api.ModLoader.GetMod(ModId);
        ModSystem? anchorSystem = targetMod?.Systems.FirstOrDefault();
        if (anchorSystem == null) return null;

        Type? aimingType = FindAimingType(anchorSystem.GetType().Assembly);
        if (aimingType == null) return null;

        const BindingFlags propFlags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        MethodInfo? getter = aimingType.GetProperty(PropertyName, propFlags)?.GetGetMethod(nonPublic: true);
        if (getter == null) return null;

        object? aimingInstance = FindAimingInstance(targetMod!.Systems, aimingType);
        if (aimingInstance == null) return null;

        return (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), aimingInstance, getter);
    }

    private static Type? FindAimingType(Assembly asm)
    {
        try
        {
            return asm.GetType(FullTypeName)
                ?? asm.GetTypes().FirstOrDefault(t => t.Name == ClassName);
        }
        catch (ReflectionTypeLoadException ex)
        {
            return ex.Types.FirstOrDefault(t => t != null && t.Name == ClassName);
        }
        catch
        {
            return null;
        }
    }

    private static object? FindAimingInstance(IEnumerable<ModSystem> systems, Type aimingType)
    {
        const BindingFlags memberFlags =
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

        foreach (ModSystem system in systems)
        {
            if (aimingType.IsInstanceOfType(system))
            {
                return system;
            }

            Type systemType = system.GetType();

            foreach (FieldInfo field in systemType.GetFields(memberFlags))
            {
                if (!aimingType.IsAssignableFrom(field.FieldType)) continue;
                object? val = field.IsStatic ? field.GetValue(null) : field.GetValue(system);
                if (val != null) return val;
            }

            foreach (PropertyInfo prop in systemType.GetProperties(memberFlags))
            {
                if (!aimingType.IsAssignableFrom(prop.PropertyType)) continue;
                if (prop.GetIndexParameters().Length > 0) continue;
                MethodInfo? getter = prop.GetGetMethod(nonPublic: true);
                if (getter == null) continue;
                object? val = getter.IsStatic ? getter.Invoke(null, null) : getter.Invoke(system, null);
                if (val != null) return val;
            }
        }

        return null;
    }

    public static void Reset()
    {
        _checkedMod = false;
        _getIsAiming = null;
    }
}