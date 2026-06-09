using PromptOptimizer.Windows.Models;

namespace PromptOptimizer.Windows.Services;

public static class PromptRenderer
{
    public static string Render(PromptPreset preset, string selectedText, string? appName)
    {
        PresetStore.Validate(preset);
        return preset.TemplateBody
            .Replace("{{selected_text}}", selectedText, StringComparison.Ordinal)
            .Replace("{{date}}", DateTime.Now.ToString("yyyy-MM-dd"), StringComparison.Ordinal)
            .Replace("{{app_name}}", string.IsNullOrWhiteSpace(appName) ? "未知" : appName, StringComparison.Ordinal);
    }
}
