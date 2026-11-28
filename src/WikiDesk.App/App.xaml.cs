using System.Windows;
using WikiDesk.App.Themes;
using WikiDesk.Core.Config;
using WikiDesk.Core.I18n;

namespace WikiDesk.App;

public partial class App : Application
{
    public static AppSettings Settings { get; private set; } = new();

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        Settings = AppSettings.Load();
        LocalizationService.Instance.CurrentLanguage = AppLanguageExtensions.FromCode(Settings.LanguageCode);
        ThemeManager.ApplyTheme(Settings.DarkTheme);
    }

    protected override void OnExit(ExitEventArgs e)
    {
        Settings.Save();
        base.OnExit(e);
    }
}
