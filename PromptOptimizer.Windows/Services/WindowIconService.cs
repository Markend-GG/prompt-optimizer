using System.IO;
using System.Windows;
using System.Windows.Media.Imaging;

namespace PromptOptimizer.Windows.Services;

public static class WindowIconService
{
    public static void Apply(Window window)
    {
        var iconPath = Path.Combine(AppContext.BaseDirectory, "Assets", "AppIcon.ico");
        if (!File.Exists(iconPath))
        {
            return;
        }

        try
        {
            window.Icon = BitmapFrame.Create(new Uri(iconPath, UriKind.Absolute));
        }
        catch
        {
        }
    }
}
