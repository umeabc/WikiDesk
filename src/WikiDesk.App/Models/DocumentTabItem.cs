using System.ComponentModel;
using System.IO;
using ICSharpCode.AvalonEdit.Document;
using WikiDesk.Core.I18n;

namespace WikiDesk.App.Models;

public sealed class DocumentTabItem : INotifyPropertyChanged
{
    private string? _filePath;
    private string? _remoteProfileId;
    private string? _remotePageTitle;
    private string? _baseTimestamp;
    private long _revisionId;
    private bool _isDirty;
    private string _customTitle = string.Empty;

    public event PropertyChangedEventHandler? PropertyChanged;

    public TextDocument Document { get; }

    public int CaretOffset { get; set; }
    public double VerticalScrollOffset { get; set; }

    public DocumentTabItem(string initialText = "")
    {
        Document = new TextDocument(initialText);
        Document.TextChanged += (_, _) =>
        {
            if (!SuppressDirtyTracking)
            {
                IsDirty = true;
            }
        };
    }

    public bool SuppressDirtyTracking { get; set; }

    public string? FilePath
    {
        get => _filePath;
        set
        {
            _filePath = value;
            NotifyHeaderChanged();
        }
    }

    public string? RemoteProfileId
    {
        get => _remoteProfileId;
        set
        {
            _remoteProfileId = value;
            NotifyHeaderChanged();
        }
    }

    public string? RemotePageTitle
    {
        get => _remotePageTitle;
        set
        {
            _remotePageTitle = value;
            NotifyHeaderChanged();
        }
    }

    public string? BaseTimestamp
    {
        get => _baseTimestamp;
        set => _baseTimestamp = value;
    }

    public long RevisionId
    {
        get => _revisionId;
        set => _revisionId = value;
    }

    public string CustomTitle
    {
        get => _customTitle;
        set
        {
            _customTitle = value;
            NotifyHeaderChanged();
        }
    }

    public bool IsDirty
    {
        get => _isDirty;
        set
        {
            if (_isDirty == value) return;
            _isDirty = value;
            NotifyHeaderChanged();
        }
    }

    public string BaseTitle
    {
        get
        {
            if (!string.IsNullOrWhiteSpace(FilePath))
            {
                return Path.GetFileName(FilePath);
            }
            if (!string.IsNullOrWhiteSpace(RemotePageTitle))
            {
                return $"🌐 {RemotePageTitle}";
            }
            if (!string.IsNullOrWhiteSpace(CustomTitle))
            {
                return CustomTitle;
            }
            return LocalizationService.Instance["Untitled"];
        }
    }

    public string TabHeader => IsDirty ? $"{BaseTitle} •" : BaseTitle;

    public void NotifyHeaderChanged()
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(BaseTitle)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(TabHeader)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(FilePath)));
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsDirty)));
    }
}

public sealed record WorkspaceFileEntry(string Name, string FullPath, string RelativePath)
{
    public override string ToString() => RelativePath;
}
