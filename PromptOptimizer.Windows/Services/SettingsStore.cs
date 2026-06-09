using System.IO;
using System.Security.Cryptography;
using System.Text;
using PromptOptimizer.Windows.Models;

namespace PromptOptimizer.Windows.Services;

public sealed class SettingsStore
{
    public Task<AppSettings> LoadAsync() => JsonFileStore.LoadAsync(AppPaths.SettingsFile, new AppSettings());

    public Task SaveAsync(AppSettings settings) => JsonFileStore.SaveAsync(AppPaths.SettingsFile, settings);

    public async Task<string> LoadApiKeyAsync()
    {
        if (!File.Exists(AppPaths.ApiKeyFile))
        {
            return "";
        }

        try
        {
            var protectedBytes = await File.ReadAllBytesAsync(AppPaths.ApiKeyFile);
            var bytes = ProtectedData.Unprotect(protectedBytes, null, DataProtectionScope.CurrentUser);
            return Encoding.UTF8.GetString(bytes);
        }
        catch
        {
            return "";
        }
    }

    public async Task SaveApiKeyAsync(string apiKey)
    {
        AppPaths.EnsureCreated();
        if (string.IsNullOrWhiteSpace(apiKey))
        {
            if (File.Exists(AppPaths.ApiKeyFile))
            {
                File.Delete(AppPaths.ApiKeyFile);
            }

            return;
        }

        var bytes = Encoding.UTF8.GetBytes(apiKey);
        var protectedBytes = ProtectedData.Protect(bytes, null, DataProtectionScope.CurrentUser);
        await File.WriteAllBytesAsync(AppPaths.ApiKeyFile, protectedBytes);
    }
}
