using System.IO;

namespace PromptOptimizer.Windows.Services;

public static class AppPaths
{
    public static string AppDataDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "PromptOptimizer");

    public static string SettingsFile => Path.Combine(AppDataDirectory, "settings.json");
    public static string PresetsFile => Path.Combine(AppDataDirectory, "presets.json");
    public static string LogsFile => Path.Combine(AppDataDirectory, "optimization-logs.json");
    public static string ApiKeyFile => Path.Combine(AppDataDirectory, "api-key.bin");

    public static void EnsureCreated() => Directory.CreateDirectory(AppDataDirectory);
}
