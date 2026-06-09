using System.Text.Json.Serialization;

namespace PromptOptimizer.Windows.Models;

public enum ProviderKind
{
    OpenAICompatible,
    Anthropic
}

public enum OptimizationLogStatus
{
    Started,
    Succeeded,
    Failed
}

public sealed class AppSettings
{
    public ProviderKind ActiveProvider { get; set; } = ProviderKind.OpenAICompatible;
    public string OpenAIBaseUrl { get; set; } = "https://api.openai.com/v1";
    public string OpenAIModel { get; set; } = "gpt-4.1-mini";
    public string AnthropicBaseUrl { get; set; } = "https://api.anthropic.com/v1";
    public string AnthropicModel { get; set; } = "claude-sonnet-4-20250514";
    public double Temperature { get; set; } = 0.2;
    public int MaxTokens { get; set; } = 2000;
    public uint HotKeyModifiers { get; set; } = 0x0002 | 0x0004;
    public uint HotKeyVirtualKey { get; set; } = 0x50;
    public bool KeepOptimizedResultOnClipboard { get; set; }
    public bool ShowSuccessNotification { get; set; } = true;
    public bool ShowFailureNotification { get; set; } = true;
    public Guid? DefaultPresetId { get; set; }

    [JsonIgnore]
    public string ActiveBaseUrl => ActiveProvider == ProviderKind.Anthropic ? AnthropicBaseUrl : OpenAIBaseUrl;

    [JsonIgnore]
    public string ActiveModel => ActiveProvider == ProviderKind.Anthropic ? AnthropicModel : OpenAIModel;
}

public sealed class PromptPreset
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public string TemplateBody { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public override string ToString() => Name;
}

public sealed class OptimizationLogEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public OptimizationLogStatus Status { get; set; }
    public string Trigger { get; set; } = "";
    public string Provider { get; set; } = "";
    public string Model { get; set; } = "";
    public Guid? PresetId { get; set; }
    public string PresetName { get; set; } = "";
    public string? SourceAppName { get; set; }
    public string? SelectedText { get; set; }
    public string? RenderedPrompt { get; set; }
    public string? OptimizedText { get; set; }
    public string? ErrorMessage { get; set; }
}

public sealed class OptimizationResult
{
    public string SelectedText { get; init; } = "";
    public string RenderedPrompt { get; init; } = "";
    public string OptimizedText { get; init; } = "";
    public PromptPreset Preset { get; init; } = new();
}
