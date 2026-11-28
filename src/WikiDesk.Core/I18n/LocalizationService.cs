using System.ComponentModel;
using System.Globalization;

namespace WikiDesk.Core.I18n;

public sealed class LocalizationService : INotifyPropertyChanged
{
    public static LocalizationService Instance { get; } = new();

    private AppLanguage _currentLanguage = AppLanguageExtensions.DetectFromSystem();

    public event PropertyChangedEventHandler? PropertyChanged;
    public event EventHandler<AppLanguage>? LanguageChanged;

    public AppLanguage CurrentLanguage
    {
        get => _currentLanguage;
        set
        {
            if (_currentLanguage == value)
            {
                return;
            }

            _currentLanguage = value;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentLanguage)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(CurrentLanguageDisplay)));
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item[]"));
            LanguageChanged?.Invoke(this, _currentLanguage);
        }
    }

    public string CurrentLanguageDisplay => _currentLanguage.DisplayName();

    public string this[string key] => Get(key);

    public string Get(string key)
    {
        var dict = Translations.GetDictionary(_currentLanguage);
        if (dict.TryGetValue(key, out var val))
        {
            return val;
        }

        var fallback = Translations.GetDictionary(AppLanguage.En);
        return fallback.TryGetValue(key, out var enVal) ? enVal : $"[{key}]";
    }

    public string Format(string key, params object[] args)
    {
        var template = Get(key);
        try
        {
            return string.Format(CultureInfo.InvariantCulture, template, args);
        }
        catch
        {
            return template;
        }
    }
}
