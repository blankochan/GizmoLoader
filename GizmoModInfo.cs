
using GizmoLoader.Attributes;

using MelonLoader;
using MelonLoader.Utils;

using System.Reflection;
using System.Runtime.Loader;

namespace GizmoLoader;

public struct GizmoModInfo
{
    public readonly string SourcePath;
    public readonly string ClonePath;
    public readonly string Hash;

    public readonly MelonAssembly Assembly;
    public readonly AssemblyLoadContext LoadContext;
    public Dictionary<string, object> FieldMapping
    {
        get => GetFieldMapping();
        set => SetFieldMapping(value);
    }

    public GizmoModInfo(MelonAssembly assembly, AssemblyLoadContext loadCtx, string path, string clonePath)
    {
        Assembly = assembly;
        LoadContext = loadCtx;
        SourcePath = path;
        Hash = assembly.Hash;
        ClonePath = clonePath;
    }


    public Dictionary<string, object> GetFieldMapping()
    {
        Dictionary<string, object> fieldMapping = new();
        foreach (MelonBase melon in this.Assembly.LoadedMelons)
        {
            /// Handle Autoproperties 
            foreach (PropertyInfo property in melon.GetType().GetProperties().Where(prop => prop.IsDefined(typeof(ReloadableProperty), false)))
            {
                FieldInfo backingField = melon.GetType().GetField($"<{property.Name}>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance);
                if (backingField != null)
                {
                    fieldMapping.Add(backingField.Name, backingField.GetValue(melon));
                }
            }
            foreach (FieldInfo field in melon.GetType().GetFields().Where(field => field.IsDefined(typeof(ReloadableField), false)))
            {
                fieldMapping.Add(field.Name, field.GetValue(melon));
            }
        }
        return fieldMapping;
    }

    public void SetFieldMapping(Dictionary<string, object> mapping)
    {
        foreach (MelonBase melon in this.Assembly.LoadedMelons)
        {
            foreach (FieldInfo field in melon.GetType().GetFields(BindingFlags.Public | BindingFlags.NonPublic))
            {
                if (mapping.TryGetValue(field.Name, out object value))
                    field.SetValue(melon, value);
            }
        }
    }
}
