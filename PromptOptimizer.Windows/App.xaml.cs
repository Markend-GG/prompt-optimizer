using System.Threading;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Interop;
using PromptOptimizer.Windows.Models;
using PromptOptimizer.Windows.Services;

namespace PromptOptimizer.Windows;

public partial class App : System.Windows.Application
{
    private Mutex? _singleInstanceMutex;
    private TrayIconService? _trayIcon;
    private HotKeyService? _hotKeyService;
    private MainWindow? _mainWindow;
    private SettingsWindow? _settingsWindow;
    private HistoryWindow? _historyWindow;
    private PresetsWindow? _presetsWindow;
    private StatusOverlayWindow? _statusOverlayWindow;
    private bool _isExiting;

    public SettingsStore SettingsStore { get; } = new();
    public PresetStore PresetStore { get; } = new();
    public OptimizationLogStore LogStore { get; } = new();
    public ProviderClient ProviderClient { get; } = new();
    public ClipboardAutomationService ClipboardAutomation { get; } = new();
    public OptimizationService OptimizationService { get; private set; } = null!;
    public StatusOverlayWindow StatusOverlay => _statusOverlayWindow ??= new StatusOverlayWindow();

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _singleInstanceMutex = new Mutex(true, "PromptOptimizer.Windows.SingleInstance", out var isNewInstance);
        if (!isNewInstance)
        {
            System.Windows.MessageBox.Show("Prompt Optimizer 已经在运行。", "Prompt Optimizer", MessageBoxButton.OK, MessageBoxImage.Information);
            Shutdown();
            return;
        }

        AppPaths.EnsureCreated();
        OptimizationService = new OptimizationService(SettingsStore, PresetStore, LogStore, ProviderClient);
        var settings = await SettingsStore.LoadAsync();
        var presets = await PresetStore.LoadAsync();
        if (settings.DefaultPresetId is null && presets.Count > 0)
        {
            settings.DefaultPresetId = presets[0].Id;
            await SettingsStore.SaveAsync(settings);
        }

        _trayIcon = new TrayIconService();
        _trayIcon.OpenRequested += (_, _) => ShowMainWindow();
        _trayIcon.SettingsRequested += (_, _) => ShowSettingsWindow();
        _trayIcon.HistoryRequested += (_, _) => ShowHistoryWindow();
        _trayIcon.PresetsRequested += (_, _) => ShowPresetsWindow();
        _trayIcon.ExitRequested += (_, _) => ExitApplication();

        _mainWindow = new MainWindow();
        _mainWindow.HideRequested += (_, _) => _mainWindow.Hide();
        _mainWindow.Closing += (_, args) =>
        {
            if (!_isExiting)
            {
                args.Cancel = true;
                _mainWindow.Hide();
            }
        };
        _mainWindow.SourceInitialized += async (_, _) => await RegisterHotKeyAsync();
        _mainWindow.Show();
        _mainWindow.Hide();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _hotKeyService?.Dispose();
        _trayIcon?.Dispose();
        _singleInstanceMutex?.ReleaseMutex();
        _singleInstanceMutex?.Dispose();
        base.OnExit(e);
    }

    public async Task RegisterHotKeyAsync()
    {
        if (_mainWindow is null)
        {
            return;
        }

        var handle = new WindowInteropHelper(_mainWindow).Handle;
        var settings = await SettingsStore.LoadAsync();
        _hotKeyService?.Dispose();
        _hotKeyService = new HotKeyService();
        _hotKeyService.HotKeyPressed += async (_, _) => await RunHotKeyOptimizationAsync();
        _hotKeyService.Register(handle, settings);
    }

    public void ShowMainWindow(string? initialText = null)
    {
        _mainWindow ??= new MainWindow();
        if (initialText is not null)
        {
            _mainWindow.SetInputText(initialText);
        }

        _mainWindow.Show();
        _mainWindow.Activate();
    }

    public void ShowSettingsWindow()
    {
        _settingsWindow ??= new SettingsWindow();
        _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }

    public void ShowHistoryWindow()
    {
        _historyWindow ??= new HistoryWindow();
        _historyWindow.Closed += (_, _) => _historyWindow = null;
        _historyWindow.Show();
        _historyWindow.Activate();
    }

    public void ShowPresetsWindow()
    {
        _presetsWindow ??= new PresetsWindow();
        _presetsWindow.Closed += (_, _) => _presetsWindow = null;
        _presetsWindow.Show();
        _presetsWindow.Activate();
    }

    private async Task RunHotKeyOptimizationAsync()
    {
        try
        {
            var settings = await SettingsStore.LoadAsync();
            var originalClipboard = ClipboardAutomation.GetClipboardText();
            var targetWindow = NativeMethods.GetForegroundWindow();
            var sourceApp = ForegroundAppService.GetForegroundProcessName();
            var selectedText = await ClipboardAutomation.CopySelectedTextAsync();
            if (string.IsNullOrWhiteSpace(selectedText))
            {
                throw new InvalidOperationException("没有检测到选中文本。");
            }

            StatusOverlay.ShowOptimizing();
            var result = await OptimizationService.OptimizeAsync(selectedText, "hotkey", sourceApp, CancellationToken.None);
            if (targetWindow != IntPtr.Zero)
            {
                NativeMethods.SetForegroundWindow(targetWindow);
                await Task.Delay(180);
            }

            await ClipboardAutomation.PasteTextAsync(result.OptimizedText);
            if (!settings.KeepOptimizedResultOnClipboard && !string.IsNullOrEmpty(originalClipboard))
            {
                ClipboardAutomation.SetClipboardText(originalClipboard);
            }

            await StatusOverlay.ShowCompletedAndHideAsync();
            if (settings.ShowSuccessNotification)
            {
                _trayIcon?.ShowBalloon("Prompt Optimizer", "已替换选中文本。", ToolTipIcon.Info);
            }
        }
        catch (Exception ex)
        {
            await StatusOverlay.ShowFailedAndHideAsync(ex.Message);
            var settings = await SettingsStore.LoadAsync();
            if (settings.ShowFailureNotification)
            {
                _trayIcon?.ShowBalloon("Prompt Optimizer", ex.Message, ToolTipIcon.Error);
            }
        }
    }

    private void ExitApplication()
    {
        _isExiting = true;
        Shutdown();
    }
}
