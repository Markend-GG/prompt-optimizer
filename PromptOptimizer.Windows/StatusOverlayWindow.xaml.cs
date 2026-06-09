using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using PromptOptimizer.Windows.Services;
using MediaColor = System.Windows.Media.Color;

namespace PromptOptimizer.Windows;

public partial class StatusOverlayWindow : Window
{
    private readonly Storyboard _floatingStoryboard;
    private readonly DispatcherTimer _frameTimer;
    private readonly List<BitmapImage> _frames;
    private int _frameIndex;

    public StatusOverlayWindow()
    {
        InitializeComponent();
        _frames = LoadPetFrames();
        if (_frames.Count > 0)
        {
            PetImage.Source = _frames[0];
        }

        _floatingStoryboard = BuildFloatingStoryboard();
        _frameTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(85)
        };
        _frameTimer.Tick += (_, _) => AdvanceFrame();
        SourceInitialized += (_, _) => EnableNoActivate();
    }

    public void ShowOptimizing()
    {
        TitleTextBlock.Text = "\u6B63\u5728\u4F18\u5316";
        SubtitleTextBlock.Text = "AI \u6B63\u5728\u91CD\u5199\u9009\u4E2D\u6587\u672C";
        StatusDot.Fill = new SolidColorBrush(MediaColor.FromRgb(59, 130, 246));
        CardBorder.BorderBrush = new SolidColorBrush(MediaColor.FromRgb(174, 181, 192));
        PositionNearCursor();
        ShowNoActivate();
        _frameTimer.Start();
        _floatingStoryboard.Begin(this, true);
    }

    public async Task ShowCompletedAndHideAsync()
    {
        _floatingStoryboard.Stop(this);
        _frameTimer.Stop();
        PetRotate.Angle = -2;
        PetTranslate.X = 0;
        PetTranslate.Y = 0;
        TitleTextBlock.Text = "\u4F18\u5316\u5B8C\u6210";
        SubtitleTextBlock.Text = "\u5DF2\u66FF\u6362\u5F53\u524D\u9009\u533A";
        StatusDot.Fill = new SolidColorBrush(MediaColor.FromRgb(34, 197, 94));
        CardBorder.BorderBrush = new SolidColorBrush(MediaColor.FromRgb(157, 184, 169));
        PositionNearCursor();
        ShowNoActivate();
        await Task.Delay(1100);
        Hide();
    }

    public async Task ShowFailedAndHideAsync(string message)
    {
        _floatingStoryboard.Stop(this);
        _frameTimer.Stop();
        TitleTextBlock.Text = "\u4F18\u5316\u5931\u8D25";
        SubtitleTextBlock.Text = message.Length > 16 ? message[..16] + "..." : message;
        StatusDot.Fill = new SolidColorBrush(MediaColor.FromRgb(239, 68, 68));
        CardBorder.BorderBrush = new SolidColorBrush(MediaColor.FromRgb(220, 150, 150));
        PositionNearCursor();
        ShowNoActivate();
        await Task.Delay(1500);
        Hide();
    }

    private void ShowNoActivate()
    {
        if (!IsVisible)
        {
            Show();
        }

        var handle = new WindowInteropHelper(this).Handle;
        if (handle != IntPtr.Zero)
        {
            NativeMethods.ShowWindow(handle, NativeMethods.SwShownoactivate);
        }
    }

    private void EnableNoActivate()
    {
        var handle = new WindowInteropHelper(this).Handle;
        if (handle == IntPtr.Zero)
        {
            return;
        }

        var exStyle = NativeMethods.GetWindowLongPtr(handle, NativeMethods.GwlExStyle);
        NativeMethods.SetWindowLongPtr(handle, NativeMethods.GwlExStyle, exStyle | NativeMethods.WsExNoActivate);
    }

    private static List<BitmapImage> LoadPetFrames()
    {
        var framesDirectory = Path.Combine(AppContext.BaseDirectory, "Assets", "HomelanderFrames");
        if (!Directory.Exists(framesDirectory))
        {
            return [];
        }

        return Directory.GetFiles(framesDirectory, "*.png")
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
            .Select(LoadBitmap)
            .ToList();
    }

    private static BitmapImage LoadBitmap(string path)
    {
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.UriSource = new Uri(path, UriKind.Absolute);
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private void AdvanceFrame()
    {
        if (_frames.Count == 0)
        {
            return;
        }

        _frameIndex = (_frameIndex + 1) % _frames.Count;
        PetImage.Source = _frames[_frameIndex];
    }

    private void PositionNearCursor()
    {
        var workArea = SystemParameters.WorkArea;
        var cursor = System.Windows.Forms.Cursor.Position;
        Left = Math.Min(cursor.X + 16, workArea.Right - Width - 12);
        Top = Math.Min(cursor.Y + 16, workArea.Bottom - Height - 12);
        if (Left < workArea.Left)
        {
            Left = workArea.Left + 12;
        }

        if (Top < workArea.Top)
        {
            Top = workArea.Top + 12;
        }
    }

    private Storyboard BuildFloatingStoryboard()
    {
        var storyboard = new Storyboard
        {
            RepeatBehavior = RepeatBehavior.Forever,
            AutoReverse = true
        };

        AddAnimation(storyboard, PetTranslate, TranslateTransform.XProperty, -1.0, 2.0, 420);
        AddAnimation(storyboard, PetTranslate, TranslateTransform.YProperty, 1.5, -2.0, 420);
        AddAnimation(storyboard, PetRotate, RotateTransform.AngleProperty, -4, 3, 420);
        AddAnimation(storyboard, StatusDot, OpacityProperty, 0.45, 1.0, 420);
        return storyboard;
    }

    private static void AddAnimation(Storyboard storyboard, DependencyObject target, DependencyProperty property, double from, double to, int milliseconds)
    {
        var animation = new DoubleAnimation(from, to, TimeSpan.FromMilliseconds(milliseconds))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
        };
        Storyboard.SetTarget(animation, target);
        Storyboard.SetTargetProperty(animation, new PropertyPath(property));
        storyboard.Children.Add(animation);
    }
}
