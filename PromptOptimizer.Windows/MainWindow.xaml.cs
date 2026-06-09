using System.Windows;
using PromptOptimizer.Windows.Models;
using PromptOptimizer.Windows.Services;

namespace PromptOptimizer.Windows;

public partial class MainWindow : Window
{
    private List<PromptPreset> _presets = [];
    private CancellationTokenSource? _generationCts;

    public event EventHandler? HideRequested;

    public MainWindow()
    {
        InitializeComponent();
        WindowIconService.Apply(this);
        Loaded += async (_, _) => await LoadPresetsAsync();
    }

    public void SetInputText(string text)
    {
        InputTextBox.Text = text;
        InputTextBox.Focus();
        InputTextBox.CaretIndex = InputTextBox.Text.Length;
    }

    private async Task LoadPresetsAsync()
    {
        var app = (App)System.Windows.Application.Current;
        var settings = await app.SettingsStore.LoadAsync();
        _presets = await app.PresetStore.LoadAsync();
        PresetComboBox.ItemsSource = _presets;
        PresetComboBox.SelectedItem = settings.DefaultPresetId is { } id
            ? _presets.FirstOrDefault(preset => preset.Id == id) ?? _presets.FirstOrDefault()
            : _presets.FirstOrDefault();
    }

    private async void GenerateButton_Click(object sender, RoutedEventArgs e)
    {
        _generationCts?.Cancel();
        _generationCts = new CancellationTokenSource();
        GenerateButton.IsEnabled = false;
        StatusTextBlock.Text = "生成中...";
        ((App)System.Windows.Application.Current).StatusOverlay.ShowOptimizing();

        try
        {
            var app = (App)System.Windows.Application.Current;
            var settings = await app.SettingsStore.LoadAsync();
            if (PresetComboBox.SelectedItem is PromptPreset selectedPreset)
            {
                settings.DefaultPresetId = selectedPreset.Id;
                await app.SettingsStore.SaveAsync(settings);
            }

            var result = await app.OptimizationService.OptimizeAsync(
                InputTextBox.Text,
                "manual",
                "PromptOptimizer",
                _generationCts.Token);
            OutputTextBox.Text = result.OptimizedText;
            StatusTextBlock.Text = "生成完成。";
            await app.StatusOverlay.ShowCompletedAndHideAsync();
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = ex.Message;
            await ((App)System.Windows.Application.Current).StatusOverlay.ShowFailedAndHideAsync(ex.Message);
            System.Windows.MessageBox.Show(ex.Message, "生成失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
        finally
        {
            GenerateButton.IsEnabled = true;
        }
    }

    private void CopyButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(OutputTextBox.Text))
        {
            StatusTextBlock.Text = "没有可复制的结果。";
            return;
        }

        System.Windows.Clipboard.SetText(OutputTextBox.Text);
        StatusTextBlock.Text = "结果已复制。";
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e) => ((App)System.Windows.Application.Current).ShowSettingsWindow();

    private void HistoryButton_Click(object sender, RoutedEventArgs e) => ((App)System.Windows.Application.Current).ShowHistoryWindow();

    private void PresetsButton_Click(object sender, RoutedEventArgs e) => ((App)System.Windows.Application.Current).ShowPresetsWindow();

    private void HideButton_Click(object sender, RoutedEventArgs e) => HideRequested?.Invoke(this, EventArgs.Empty);
}
