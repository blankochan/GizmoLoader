using MelonLoader;
using MelonLoader.Utils;

[assembly: MelonInfo(typeof(GizmoLoader.GizmoMain), BuildInfo.Name, BuildInfo.Version, BuildInfo.Author)]
[assembly: MelonColor(255, 255, 170, 238)] // #FAE pink :3

namespace GizmoLoader;

public class GizmoMain : MelonPlugin
{
    static internal MelonLogger.Instance Logger => Melon<GizmoMain>.Logger;
    private static MelonPreferences_Category preferences_Category = MelonPreferences.CreateCategory("GizmoLoader");

    private MelonPreferences_Entry<string> modsDirectory_pref = preferences_Category.CreateEntry<string>("ModsDirectory", "/UserData/GizmoMods/");
    private MelonPreferences_Entry<string> tmpDirectory_pref = preferences_Category.CreateEntry<string>("TmpDirectory", "/UserData/GizmoTemp");

    private const NotifyFilters Filters = NotifyFilters.Attributes
                             | NotifyFilters.CreationTime
                             | NotifyFilters.DirectoryName
                             | NotifyFilters.FileName
                             | NotifyFilters.LastAccess
                             | NotifyFilters.LastWrite
                             | NotifyFilters.Security
                             | NotifyFilters.Size;
    private FileSystemWatcher watcher;
    private FileSystemWatcher prefWatcher;


    public static string GizmoModsDirectory;
    public static string GizmoTempDirectory;

    public override void OnPreferencesLoaded()
    {
        GizmoModsDirectory = modsDirectory_pref.Value;
        GizmoTempDirectory = tmpDirectory_pref.Value;
    }


    void clearTmpDirectory()
    {
        string dir = MelonEnvironment.MelonBaseDirectory + GizmoTempDirectory;
        if (!Directory.Exists(dir))
            return;

        var tmpFiles = Directory.GetFiles(dir);
        foreach (var fileInfo in tmpFiles)
        {
            File.Delete(fileInfo);
        }
    }

    public override void OnApplicationQuit()
    {
        clearTmpDirectory();
    }

    public override void OnEarlyInitializeMelon()
    {
        preferences_Category.SetFilePath("UserData/GizmoLoader.toml", autoload: true);

        #region prefWatcher
        prefWatcher = new(MelonEnvironment.UserDataDirectory);
        prefWatcher.NotifyFilter = Filters;
        prefWatcher.Filter = "GizmoLoader.toml";
        prefWatcher.EnableRaisingEvents = true;
        prefWatcher.Changed += new FileSystemEventHandler(UpdatePrefs);
        #endregion

        if (!File.Exists($"{MelonEnvironment.UserDataDirectory}/GizmoLoader.toml"))
            preferences_Category.SaveToFile();
        if (!Directory.Exists(MelonEnvironment.MelonBaseDirectory + modsDirectory_pref.Value))
            Directory.CreateDirectory(MelonEnvironment.MelonBaseDirectory + modsDirectory_pref.Value);
        if (!Directory.Exists(MelonEnvironment.MelonBaseDirectory + tmpDirectory_pref.Value))
            Directory.CreateDirectory(MelonEnvironment.MelonBaseDirectory + tmpDirectory_pref.Value);



        watcher = new(MelonEnvironment.MelonBaseDirectory + modsDirectory_pref.Value);
        watcher.NotifyFilter = Filters;
        watcher.Filter = "*.dll";
        watcher.EnableRaisingEvents = true;

        watcher.Created += new FileSystemEventHandler(GizmoLoader.Loader.OnCreated);
        watcher.Deleted += new FileSystemEventHandler(GizmoLoader.Loader.OnDeleted);
        watcher.Changed += new FileSystemEventHandler(GizmoLoader.Loader.OnChanged);


        clearTmpDirectory();
        LoggerInstance.Msg("===GIZMOLOADER LOADED===");

        foreach (var File in Directory.GetFiles(MelonEnvironment.MelonBaseDirectory + modsDirectory_pref.Value))
            Loader.Load(File);
    }

    private void UpdatePrefs(object sender, FileSystemEventArgs e) => preferences_Category.LoadFromFile(false);
}
