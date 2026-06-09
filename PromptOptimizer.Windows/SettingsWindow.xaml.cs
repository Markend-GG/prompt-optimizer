using System.Globalization;
using System.Windows;
using PromptOptimizer.Windows.Models;
using PromptOptimizer.Windows.Services;

namespace PromptOptimizer.Windows;

public partial class SettingsWindow : Window
{
    private List<PromptPreset> _presets = [];

    public SettingsWindow()
    {
        InitializeComponent();
        WindowIconService.Apply(this);
        ProviderComboBox.ItemsSource = Enum.GetValues<ProviderKind>();
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        var app = (App)System.Windows.Application.Current;
        var settings = await app.SettingsStore.LoadAsync();
        var apiKey = await app.SettingsStore.LoadApiKeyAsync();
        _presets = await app.PresetStore.LoadAsync();

        ProviderComboBox.SelectedItem = settings.ActiveProvider;
        OpenAIBaseUrlTextBox.Text = settings.OpenAIBaseUrl;
        OpenAIModelTextBox.Text = settings.OpenAIModel;
        AnthropicBaseUrlTextBox.Text = settings.AnthropicBaseUrl;
        AnthropicModelTextBox.Text = settings.AnthropicModel;
        ApiKeyPasswordBox.Password = apiKey;
        TemperatureTextBox.Text = settings.Temperature.ToString(CultureInfo.InvariantCulture);
        MaxTokensTextBox.Text = settings.MaxTokens.ToString(CultureInfo.InvariantCulture);
        DefaultPresetComboBox.ItemsSource = _presets;
        DefaultPresetComboBox.SelectedItem = settings.DefaultPresetId is { } id
            ? _presets.FirstOrDefault(preset => preset.Id == id) ?? _presets.FirstOrDefault()
            : _presets.FirstOrDefault();

        CtrlCheckBox.IsChecked = (settings.HotKeyModifiers & NativeMethods.ModControl) != 0;
        AltCheckBox.IsChecked = (settings.HotKeyModifiers & NativeMethods.ModAlt) != 0;
        ShiftCheckBox.IsChecked = (settings.HotKeyModifiers & NativeMethods.ModShift) != 0;
        WinCheckBox.IsChecked = (settings.HotKeyModifiers & NativeMethods.ModWin) != 0;
        HotKeyTextBox.Text = ((char)settings.HotKeyVirtualKey).ToString();
        KeepClipboardCheckBox.IsChecked = settings.KeepOptimizedResultOnClipboard;
        SuccessNotificationCheckBox.IsChecked = settings.ShowSuccessNotification;
        FailureNotificationCheckBox.IsChecked = settings.ShowFailureNotification;
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            if (!double.TryParse(TemperatureTextBox.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var temperature))
            {
                throw new InvalidOperationException("Temperature 必须是数字。");
            }

            if (!int.TryParse(MaxTokensTextBox.Text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var maxTokens) || maxTokens <= 0)
            {
                throw new InvalidOperationException("Max Tokens 必须是正整数。");
            }

            if (string.IsNullOrWhiteSpace(HotKeyTextBox.Text))
            {
                throw new InvalidOperationException("快捷键按键不能为空。");
            }

            var hotKeyChar = char.ToUpperInvariant(HotKeyTextBox.Text.Trim()[0]);
            if (hotKeyChar < 'A' || hotKeyChar > 'Z')
            {
                throw new InvalidOperationException("快捷键按键首版仅支持 A-Z。");
            }

            var modifiers = 0u;
            if (CtrlCheckBox.IsChecked == true) modifiers |= NativeMethods.ModControl;
            if (AltCheckBox.IsChecked == true) modifiers |= NativeMethods.ModAlt;
            if (ShiftCheckBox.IsChecked == true) modifiers |= NativeMethods.ModShift;
            if (WinCheckBox.IsChecked == true) modifiers |= NativeMethods.ModWin;
            if (modifiers == 0)
            {
                throw new InvalidOperationException("快捷键至少需要一个修饰键。");
            }

            var app = (App)System.Windows.Application.Current;
            var settings = new AppSettings
            {
                ActiveProvider = (ProviderKind)(ProviderComboBox.SelectedItem ?? ProviderKind.OpenAICompatible),
                OpenAIBaseUrl = OpenAIBaseUrlTextBox.Text.Trim(),
                OpenAIModel = OpenAIModelTextBox.Text.Trim(),
                AnthropicBaseUrl = AnthropicBaseUrlTextBox.Text.Trim(),
                AnthropicModel = AnthropicModelTextBox.Text.Trim(),
                Temperature = temperature,
                MaxTokens = maxTokens,
                DefaultPresetId = (DefaultPresetComboBox.SelectedItem as PromptPreset)?.Id,
                HotKeyModifiers = modifiers,
                HotKeyVirtualKey = hotKeyChar,
                KeepOptimizedResultOnClipboard = KeepClipboardCheckBox.IsChecked == true,
                ShowSuccessNotification = SuccessNotificationCheckBox.IsChecked == true,
                ShowFailureNotification = FailureNotificationCheckBox.IsChecked == true
            };

            await app.SettingsStore.SaveAsync(settings);
            await app.SettingsStore.SaveApiKeyAsync(ApiKeyPasswordBox.Password);
            await app.RegisterHotKeyAsync();
            StatusTextBlock.Text = "设置已保存。";
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = ex.Message;
            System.Windows.MessageBox.Show(ex.Message, "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void ClearHistoryButton_Click(object sender, RoutedEventArgs e)
    {
        if (System.Windows.MessageBox.Show("确认清空全部历史记录？", "清空历史", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        await ((App)System.Windows.Application.Current).LogStore.ClearAsync();
        StatusTextBlock.Text = "历史记录已清空。";
    }
}
