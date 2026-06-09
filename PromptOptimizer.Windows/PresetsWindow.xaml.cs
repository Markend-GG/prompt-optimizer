using System.Windows;
using System.Windows.Controls;
using PromptOptimizer.Windows.Models;
using PromptOptimizer.Windows.Services;

namespace PromptOptimizer.Windows;

public partial class PresetsWindow : Window
{
    private List<PromptPreset> _presets = [];

    public PresetsWindow()
    {
        InitializeComponent();
        WindowIconService.Apply(this);
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _presets = await ((App)System.Windows.Application.Current).PresetStore.LoadAsync();
        PresetsListBox.ItemsSource = null;
        PresetsListBox.ItemsSource = _presets;
        PresetsListBox.SelectedIndex = _presets.Count > 0 ? 0 : -1;
        StatusTextBlock.Text = $"共 {_presets.Count} 个预设。";
    }

    private void PresetsListBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (PresetsListBox.SelectedItem is not PromptPreset preset)
        {
            NameTextBox.Clear();
            DescriptionTextBox.Clear();
            TemplateTextBox.Clear();
            return;
        }

        NameTextBox.Text = preset.Name;
        DescriptionTextBox.Text = preset.Description;
        TemplateTextBox.Text = preset.TemplateBody;
    }

    private void NewButton_Click(object sender, RoutedEventArgs e)
    {
        var preset = new PromptPreset
        {
            Name = "新预设",
            Description = "",
            TemplateBody = "请优化下面的提示词：\n\n{{selected_text}}"
        };
        _presets.Add(preset);
        RefreshList(preset);
    }

    private void DuplicateButton_Click(object sender, RoutedEventArgs e)
    {
        if (PresetsListBox.SelectedItem is not PromptPreset source)
        {
            return;
        }

        var preset = new PromptPreset
        {
            Name = source.Name + " 副本",
            Description = source.Description,
            TemplateBody = source.TemplateBody
        };
        _presets.Add(preset);
        RefreshList(preset);
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (PresetsListBox.SelectedItem is not PromptPreset preset)
        {
            return;
        }

        if (_presets.Count <= 1)
        {
            System.Windows.MessageBox.Show("至少需要保留一个预设。", "无法删除", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _presets.Remove(preset);
        RefreshList(_presets.FirstOrDefault());
    }

    private async void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        PromptPreset? selectedPreset = PresetsListBox.SelectedItem as PromptPreset;
        if (selectedPreset is not null)
        {
            selectedPreset.Name = NameTextBox.Text.Trim();
            selectedPreset.Description = DescriptionTextBox.Text.Trim();
            selectedPreset.TemplateBody = TemplateTextBox.Text;
        }

        try
        {
            var app = (App)System.Windows.Application.Current;
            await app.PresetStore.SaveAsync(_presets);
            var settings = await app.SettingsStore.LoadAsync();
            if (settings.DefaultPresetId is null || _presets.All(preset => preset.Id != settings.DefaultPresetId))
            {
                settings.DefaultPresetId = _presets[0].Id;
                await app.SettingsStore.SaveAsync(settings);
            }

            StatusTextBlock.Text = "预设已保存。";
            RefreshList(selectedPreset);
        }
        catch (Exception ex)
        {
            StatusTextBlock.Text = ex.Message;
            System.Windows.MessageBox.Show(ex.Message, "保存失败", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private async void SetDefaultButton_Click(object sender, RoutedEventArgs e)
    {
        if (PresetsListBox.SelectedItem is not PromptPreset preset)
        {
            return;
        }

        var app = (App)System.Windows.Application.Current;
        var settings = await app.SettingsStore.LoadAsync();
        settings.DefaultPresetId = preset.Id;
        await app.SettingsStore.SaveAsync(settings);
        StatusTextBlock.Text = $"已设为默认：{preset.Name}";
    }

    private void RefreshList(PromptPreset? selected)
    {
        PresetsListBox.ItemsSource = null;
        PresetsListBox.ItemsSource = _presets;
        if (selected is not null)
        {
            PresetsListBox.SelectedItem = selected;
        }
    }
}
