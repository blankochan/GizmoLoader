using GizmoLoader.Attributes;

using MelonLoader;
using MelonLoader.Utils;

using System.Reflection;
using System.Runtime.Loader;

namespace GizmoLoader;

public static class Loader
{
    private static Dictionary<string, GizmoModInfo> loadedGizmoMods = new();
    public static IReadOnlyDictionary<string, GizmoModInfo> LoadedGizmoMods = loadedGizmoMods;


    private static string sha256File(string path)
    {
        using (var hasher = System.Security.Cryptography.SHA256.Create())
        {
            return Convert.ToHexString(hasher.ComputeHash(File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read)));
        }
    }

    internal static void OnCreated(object sender, FileSystemEventArgs e)
    {
        GizmoMain.Logger.Msg("Late Loading: " + e.Name);
        Load(e.FullPath);
    }

    internal static void OnChanged(object sender, FileSystemEventArgs e)
    {
        if (!LoadedGizmoMods.TryGetValue(e.FullPath, out GizmoModInfo oldInstance))
            return;

        if (sha256File(e.FullPath) == oldInstance.Hash)
            return;

        GizmoMain.Logger.Msg("Reloading: " + e.Name);
        var fieldMapping = oldInstance.FieldMapping;

        Unload(e.FullPath);
        Load(e.FullPath, isReload: true, fieldMapping: fieldMapping);

    }

    internal static void OnDeleted(object sender, FileSystemEventArgs e)
    {
        GizmoMain.Logger.Msg("Unloading: " + e.Name);
        Unload(e.FullPath);
    }

    private static string cloneToTmp(string sourcePath)
    {
        string cloneFileName = $"{Guid.NewGuid()}.dll";
        string clonePath = Path.Combine(MelonEnvironment.MelonBaseDirectory + GizmoMain.GizmoTempDirectory, cloneFileName);

        File.Copy(sourcePath, clonePath);
        return clonePath;
    }

    public static GizmoModInfo Load(string path, bool isReload = false, Dictionary<string, object> fieldMapping = null)
    {
        if (loadedGizmoMods.ContainsKey(path))
            throw new ArgumentException($"{path} is already loaded");

        string clonePath = cloneToTmp(path);
        using (FileStream fs = File.Open(clonePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
        {
            AssemblyLoadContext loadCtx = new("GizmoLoader IsolatedAssemblyContext: " + path, true);
            Assembly rawAssembly = loadCtx.LoadFromStream(fs);
            MelonAssembly newMelonAssembly = MelonAssembly.LoadMelonAssembly(clonePath, rawAssembly, true);

            GizmoModInfo modInfo = new(newMelonAssembly, loadCtx, path, clonePath);
            if (fieldMapping != null)
                modInfo.FieldMapping = fieldMapping;
            foreach (MelonBase melon in newMelonAssembly.LoadedMelons)
            {
                if (melon.GetType().GetMethod("OnGizmoLoaded") is MethodInfo gizmoLateLoadedMethod)
                    gizmoLateLoadedMethod.Invoke(melon, null);

                if (isReload)
                    if (melon.GetType().GetMethod("OnGizmoReload") is MethodInfo gizmoReloadMethod)
                        gizmoReloadMethod.Invoke(melon, null);

                melon.Register();
            }

            loadedGizmoMods.Add(path, modInfo);
            return modInfo;
        }
    }

    public static void Unload(string path)
    {
        if (!loadedGizmoMods.TryGetValue(path, out GizmoModInfo modInfo))
            return;

        MelonAssembly assembly = modInfo.Assembly;
        assembly.UnregisterMelons();

        FieldInfo field = typeof(MelonAssembly).GetField("loadedAssemblies", BindingFlags.NonPublic | BindingFlags.Static); // Yummy Reflection
        List<MelonAssembly> internalAssemblies = field.GetValue(null) as List<MelonAssembly>;
        internalAssemblies.Remove(assembly);
        field.SetValue(null, internalAssemblies);

        modInfo.LoadContext.Unload();
        loadedGizmoMods.Remove(path);
        File.Delete(modInfo.ClonePath);
    }
}
