using System.Windows;
using System.Windows.Media;

namespace WikiDesk.App.Themes;

public static class ThemeManager
{
    public static bool IsDark { get; private set; }

    public static void ApplyTheme(bool dark)
    {
        IsDark = dark;
        var res = Application.Current?.Resources;
        if (res is null)
        {
            return;
        }

        if (dark)
        {
            SetBrush(res, "WindowBgBrush", "#181A1F");
            SetBrush(res, "SurfaceBgBrush", "#21252B");
            SetBrush(res, "HeaderBgBrush", "#282C34");
            SetBrush(res, "ToolbarBgBrush", "#21252B");
            SetBrush(res, "EditorBgBrush", "#1B1E24");
            SetBrush(res, "InputBgBrush", "#15171C");
            SetBrush(res, "PrimaryFgBrush", "#E6E8EE");
            SetBrush(res, "SecondaryFgBrush", "#9DA5B4");
            SetBrush(res, "AccentBrush", "#3B82F6");
            SetBrush(res, "AccentFgBrush", "#FFFFFF");
            SetBrush(res, "BorderBrushKey", "#343A46");
            SetBrush(res, "HoverBgBrush", "#2F3542");
            SetBrush(res, "SelectedBgBrush", "#2C3E5A");
            SetBrush(res, "StatusBarBgBrush", "#14161B");
            SetBrush(res, "StatusBarFgBrush", "#C8CCD4");
        }
        else
        {
            SetBrush(res, "WindowBgBrush", "#F3F4F6");
            SetBrush(res, "SurfaceBgBrush", "#FFFFFF");
            SetBrush(res, "HeaderBgBrush", "#ECEFF4");
            SetBrush(res, "ToolbarBgBrush", "#F8F9FB");
            SetBrush(res, "EditorBgBrush", "#FFFFFF");
            SetBrush(res, "InputBgBrush", "#FFFFFF");
            SetBrush(res, "PrimaryFgBrush", "#1F2328");
            SetBrush(res, "SecondaryFgBrush", "#57606A");
            SetBrush(res, "AccentBrush", "#2563EB");
            SetBrush(res, "AccentFgBrush", "#FFFFFF");
            SetBrush(res, "BorderBrushKey", "#D0D7DE");
            SetBrush(res, "HoverBgBrush", "#E5E9F0");
            SetBrush(res, "SelectedBgBrush", "#DBEAFE");
            SetBrush(res, "StatusBarBgBrush", "#1E40AF");
            SetBrush(res, "StatusBarFgBrush", "#FFFFFF");
        }
    }

    private static void SetBrush(ResourceDictionary dict, string key, string hex)
    {
        var color = (Color)ColorConverter.ConvertFromString(hex);
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        dict[key] = brush;
    }
}
