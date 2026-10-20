using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;

namespace LineKnowledgeManager.Models;

public abstract class ObservableObject : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        return true;
    }

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public sealed class MessageRecord : ObservableObject
{
    private string _text = string.Empty;
    private List<string> _topicIds = [];

    public string Id { get; set; } = string.Empty;
    public string SourcePath { get; set; } = string.Empty;
    public string SourceName { get; set; } = string.Empty;
    public int SourceLine { get; set; }
    public string ChatName { get; set; } = string.Empty;
    public DateTime? Timestamp { get; set; }
    public string Sender { get; set; } = string.Empty;

    public string Text
    {
        get => _text;
        set => SetProperty(ref _text, value);
    }

    public bool IsSystem { get; set; }
    public bool HasAttachment { get; set; }

    public List<string> TopicIds
    {
        get => _topicIds;
        set => SetProperty(ref _topicIds, value ?? []);
    }

    [JsonIgnore]
    public string DisplayTime => Timestamp?.ToString("yyyy-MM-dd HH:mm") ?? "未辨識時間";

    [JsonIgnore]
    public string Preview => Text.Replace("\r", " ").Replace("\n", " ").Trim();

    [JsonIgnore]
    public string SourceHint => $"{SourceName} · 第 {SourceLine} 行";
}

public sealed class TopicRecord : ObservableObject
{
    private string _title = string.Empty;
    private string _status = "待整理";
    private List<string> _messageIds = [];

    public string Id { get; set; } = Guid.NewGuid().ToString("N");

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Description { get; set; } = string.Empty;

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public List<string> MessageIds
    {
        get => _messageIds;
        set
        {
            if (SetProperty(ref _messageIds, value ?? []))
            {
                OnPropertyChanged(nameof(MessageCount));
            }
        }
    }

    public DateTime? FirstMessageAt { get; set; }
    public DateTime? LastMessageAt { get; set; }

    [JsonIgnore]
    public int MessageCount => MessageIds.Count;

    [JsonIgnore]
    public string DateRange
    {
        get
        {
            if (FirstMessageAt is null && LastMessageAt is null)
            {
                return "尚無訊息";
            }

            if (FirstMessageAt?.Date == LastMessageAt?.Date)
            {
                return FirstMessageAt?.ToString("yyyy-MM-dd") ?? string.Empty;
            }

            return $"{FirstMessageAt:yyyy-MM-dd} ～ {LastMessageAt:yyyy-MM-dd}";
        }
    }

    public override string ToString() => Title;
}

public sealed class KnowledgeCard : ObservableObject
{
    private string _title = string.Empty;
    private string _summary = string.Empty;
    private string _verifiedContent = string.Empty;
    private string _unverifiedContent = string.Empty;
    private string _sources = string.Empty;
    private string _status = "待查證";
    private string _provider = "本機整理";

    public string Id { get; set; } = Guid.NewGuid().ToString("N");
    public string TopicId { get; set; } = string.Empty;

    public string Title
    {
        get => _title;
        set => SetProperty(ref _title, value);
    }

    public string Summary
    {
        get => _summary;
        set => SetProperty(ref _summary, value);
    }

    public string VerifiedContent
    {
        get => _verifiedContent;
        set => SetProperty(ref _verifiedContent, value);
    }

    public string UnverifiedContent
    {
        get => _unverifiedContent;
        set => SetProperty(ref _unverifiedContent, value);
    }

    public string Sources
    {
        get => _sources;
        set => SetProperty(ref _sources, value);
    }

    public string VerifiedAt { get; set; } = string.Empty;

    public string Status
    {
        get => _status;
        set => SetProperty(ref _status, value);
    }

    public string Provider
    {
        get => _provider;
        set => SetProperty(ref _provider, value);
    }

    public List<string> EvidenceMessageIds { get; set; } = [];
}

public sealed class SearchResultRecord
{
    public string Title { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public string Snippet { get; set; } = string.Empty;
    public string Source { get; set; } = "AnySearch";

    public override string ToString() => Title;
}

public sealed class WorkspaceState
{
    public List<MessageRecord> Messages { get; set; } = [];
    public List<TopicRecord> Topics { get; set; } = [];
    public List<KnowledgeCard> Cards { get; set; } = [];
    public AiProviderSettings Ai { get; set; } = new();
    public DateTime LastSavedAt { get; set; } = DateTime.Now;
}

public enum AiProviderKind
{
    Local,
    CodexSubscription,
    ClaudeSubscription
}

public sealed class AiProviderSettings
{
    public AiProviderKind SelectedProvider { get; set; } = AiProviderKind.Local;
    public string CodexCommand { get; set; } = "codex";
    public string ClaudeCommand { get; set; } = "claude";
    public string AnySearchNodeCommand { get; set; } = "node";
    public string AnySearchScriptPath { get; set; } = string.Empty;
}
