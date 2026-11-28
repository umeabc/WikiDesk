using System.Globalization;

namespace WikiDesk.Core.I18n;

public enum AppLanguage
{
    En,
    ZhCn,
    Ja
}

public static class AppLanguageExtensions
{
    public static string ToCode(this AppLanguage language) => language switch
    {
        AppLanguage.ZhCn => "zh-CN",
        AppLanguage.Ja => "ja",
        _ => "en"
    };

    public static string DisplayName(this AppLanguage language) => language switch
    {
        AppLanguage.ZhCn => "简体中文 (zh-CN)",
        AppLanguage.Ja => "日本語 (jp)",
        _ => "English (en)"
    };

    public static AppLanguage FromCode(string? code)
    {
        if (string.IsNullOrWhiteSpace(code))
        {
            return DetectFromSystem();
        }

        var normalized = code.Trim().ToLowerInvariant().Replace('_', '-');
        if (normalized.StartsWith("zh"))
        {
            return AppLanguage.ZhCn;
        }

        if (normalized.StartsWith("ja") || normalized == "jp")
        {
            return AppLanguage.Ja;
        }

        return AppLanguage.En;
    }

    public static AppLanguage DetectFromSystem()
    {
        var uiName = CultureInfo.CurrentUICulture.Name.ToLowerInvariant();
        if (uiName.StartsWith("zh"))
        {
            return AppLanguage.ZhCn;
        }

        if (uiName.StartsWith("ja"))
        {
            return AppLanguage.Ja;
        }

        return AppLanguage.En;
    }
}
