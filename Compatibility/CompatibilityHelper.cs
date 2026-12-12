using System.Reflection;
using Vintagestory.API.Client;
using Vintagestory.API.Common;

namespace ZoomMod.Compatibility;

public sealed class CompatibilityHelper(string modId, string namespaceName, string className, string propertyName)
{
    private readonly string _modId = modId;
    private readonly string _className = className;
    private readonly string _fullTypeName = string.IsNullOrWhiteSpace(namespaceName)
            ? className
            : $"{namespaceName}.{className}";
    private readonly string _propertyName = propertyName;

    private bool _checkedMod;
    private Func<bool>? _getIsActive;

    public void Initialize(ICoreClientAPI api)
    {
        Reset();
        _checkedMod = true;

        if (!api.ModLoader.IsModEnabled(_modId)) return;

        _getIsActive = ResolveGetter(api);
    }

    public bool IsActive
    {
        get
        {
            if (!_checkedMod || _getIsActive == null) return false;

            try
            {
                return _getIsActive();
            }
            catch
            {
                Reset();
                return false;
            }
        }
    }

    private Func<bool>? ResolveGetter(ICoreClientAPI api)
    {
        Mod? targetMod = api.ModLoader.GetMod(_modId);
        ModSystem? activeSystem = targetMod?.Systems.FirstOrDefault();
        if (activeSystem == null) return null;

        Assembly asm = activeSystem.GetType().Assembly;
        Type? targetType = null;

        try
        {
            targetType = asm.GetType(_fullTypeName)
                ?? asm.GetTypes().FirstOrDefault(t => t.Name == _className);
        }
        catch (ReflectionTypeLoadException ex)
        {
            targetType = ex.Types.FirstOrDefault(t => t != null && t.Name == _className);
        }
        catch
        {
            return null;
        }

        if (targetType == null) return null;

        const BindingFlags flags = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static;
        PropertyInfo? prop = targetType.GetProperty(_propertyName, flags);
        MethodInfo? getter = prop?.GetGetMethod(nonPublic: true);
        if (getter == null) return null;

        return (Func<bool>)Delegate.CreateDelegate(typeof(Func<bool>), getter);
    }

    public void Reset()
    {
        _checkedMod = false;
        _getIsActive = null;
    }
}