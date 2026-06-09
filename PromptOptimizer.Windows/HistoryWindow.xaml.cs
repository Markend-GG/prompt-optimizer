using System.Windows;
using System.Windows.Controls;
using PromptOptimizer.Windows.Models;
using PromptOptimizer.Windows.Services;

namespace PromptOptimizer.Windows;

public partial class HistoryWindow : Window
{
    private List<OptimizationLogEntry> _logs = [];

    public HistoryWindow()
    {
        InitializeComponent();
        WindowIconService.Apply(this);
        Loaded += async (_, _) => await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _logs = await ((App)System.Windows.Application.Current).LogStore.LoadAsync();
        LogsDataGrid.ItemsSource = _logs;
        StatusTextBlock.Text = $"共 {_logs.Count} 条记录。";
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e) => await LoadAsync();

    private async void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        if (System.Windows.MessageBox.Show("确认清空全部历史记录？", "清空历史", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
        {
            return;
        }

        await ((App)System.Windows.Application.Current).LogStore.ClearAsync();
        SelectedTextBox.Clear();
        PromptTextBox.Clear();
        ResultTextBox.Clear();
        await LoadAsync();
    }

    private void CopyResultButton_Click(object sender, RoutedEventArgs e)
    {
        if (LogsDataGrid.SelectedItem is not OptimizationLogEntry entry || string.IsNullOrWhiteSpace(entry.OptimizedText))
        {
            StatusTextBlock.Text = "没有可复制的结果。";
            return;
        }

        System.Windows.Clipboard.SetText(entry.OptimizedText);
        StatusTextBlock.Text = "结果已复制。";
    }

    private void LogsDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (LogsDataGrid.SelectedItem is not OptimizationLogEntry entry)
        {
            return;
        }

        SelectedTextBox.Text = entry.SelectedText ?? "";
        PromptTextBox.Text = entry.RenderedPrompt ?? "";
        ResultTextBox.Text = entry.OptimizedText ?? entry.ErrorMessage ?? "";
    }
}
