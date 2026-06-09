using PromptOptimizer.Windows.Models;

namespace PromptOptimizer.Windows.Services;

public sealed class OptimizationService
{
    private readonly SettingsStore _settingsStore;
    private readonly PresetStore _presetStore;
    private readonly OptimizationLogStore _logStore;
    private readonly ProviderClient _providerClient;

    public OptimizationService(
        SettingsStore settingsStore,
        PresetStore presetStore,
        OptimizationLogStore logStore,
        ProviderClient providerClient)
    {
        _settingsStore = settingsStore;
        _presetStore = presetStore;
        _logStore = logStore;
        _providerClient = providerClient;
    }

    public async Task<OptimizationResult> OptimizeAsync(string selectedText, string trigger, string? appName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(selectedText))
        {
            throw new InvalidOperationException("请输入或选中需要优化的文本。");
        }

        var settings = await _settingsStore.LoadAsync();
        var apiKey = await _settingsStore.LoadApiKeyAsync();
        var presets = await _presetStore.LoadAsync();
        var preset = ResolveDefaultPreset(settings, presets);
        var renderedPrompt = PromptRenderer.Render(preset, selectedText, appName);

        var startedEntry = CreateLog(
            OptimizationLogStatus.Started,
            trigger,
            settings,
            preset,
            appName,
            selectedText,
            renderedPrompt,
            null,
            null);
        await _logStore.AppendAsync(startedEntry);

        try
        {
            var optimizedText = await _providerClient.OptimizeAsync(settings, apiKey, renderedPrompt, cancellationToken);
            await _logStore.AppendAsync(CreateLog(
                OptimizationLogStatus.Succeeded,
                trigger,
                settings,
                preset,
                appName,
                selectedText,
                renderedPrompt,
                optimizedText,
                null));

            return new OptimizationResult
            {
                SelectedText = selectedText,
                RenderedPrompt = renderedPrompt,
                OptimizedText = optimizedText,
                Preset = preset
            };
        }
        catch (Exception ex)
        {
            await _logStore.AppendAsync(CreateLog(
                OptimizationLogStatus.Failed,
                trigger,
                settings,
                preset,
                appName,
                selectedText,
                renderedPrompt,
                null,
                ex.Message));
            throw;
        }
    }

    private static PromptPreset ResolveDefaultPreset(AppSettings settings, List<PromptPreset> presets)
    {
        if (presets.Count == 0)
        {
            throw new InvalidOperationException("没有可用提示词预设。");
        }

        return settings.DefaultPresetId is { } id
            ? presets.FirstOrDefault(preset => preset.Id == id) ?? presets[0]
            : presets[0];
    }

    private static OptimizationLogEntry CreateLog(
        OptimizationLogStatus status,
        string trigger,
        AppSettings settings,
        PromptPreset preset,
        string? appName,
        string? selectedText,
        string? renderedPrompt,
        string? optimizedText,
        string? errorMessage) => new()
    {
        Status = status,
        Trigger = trigger,
        Provider = settings.ActiveProvider.ToString(),
        Model = settings.ActiveModel,
        PresetId = preset.Id,
        PresetName = preset.Name,
        SourceAppName = appName,
        SelectedText = selectedText,
        RenderedPrompt = renderedPrompt,
        OptimizedText = optimizedText,
        ErrorMessage = errorMessage
    };
}
