using System.Collections.ObjectModel;
using System.Text;
using LineKnowledgeManager.Models;
using LineKnowledgeManager.Services;

namespace LineKnowledgeManager;

public sealed class MainViewModel : ObservableObject
{
    private readonly WorkspaceStore _store = new();
    private readonly LineTextParser _parser = new();
    private WorkspaceState _state = new();
    private TopicRecord? _selectedTopic;
    private MessageRecord? _selectedMessage;
    private KnowledgeCard? _selectedCard;
    private string _searchText = string.Empty;
    private string _lawQuery = string.Empty;
    private string _selectedProvider = ProviderLabels.Local;
    private string _statusMessage = "準備就緒";
    private string _providerStatus = "本機整理模式";
    private bool _showUnassigned;
    private bool _isBusy;

    public ObservableCollection<MessageRecord> Messages { get; } = [];
    public ObservableCollection<MessageRecord> FilteredMessages { get; } = [];
    public ObservableCollection<TopicRecord> Topics { get; } = [];
    public ObservableCollection<KnowledgeCard> Cards { get; } = [];
    public ObservableCollection<SearchResultRecord> LawResults { get; } = [];

    public IReadOnlyList<string> ProviderOptions { get; } =
    [
        ProviderLabels.Local,
        ProviderLabels.Codex,
        ProviderLabels.Claude,
    ];

    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                ApplyFilters();
            }
        }
    }

    public string LawQuery
    {
        get => _lawQuery;
        set => SetProperty(ref _lawQuery, value);
    }

    public string SelectedProvider
    {
        get => _selectedProvider;
        set
        {
            if (SetProperty(ref _selectedProvider, value))
            {
                _state.Ai.SelectedProvider = ProviderLabels.ToKind(value);
                ProviderStatus = value == ProviderLabels.Local
                    ? "本機整理，不送出資料"
                    : "將呼叫本機 CLI；首次使用請先完成登入";
            }
        }
    }

    public string StatusMessage
    {
        get => _statusMessage;
        private set => SetProperty(ref _statusMessage, value);
    }

    public string ProviderStatus
    {
        get => _providerStatus;
        private set => SetProperty(ref _providerStatus, value);
    }

    public bool IsBusy
    {
        get => _isBusy;
        private set => SetProperty(ref _isBusy, value);
    }

    public bool ShowUnassigned
    {
        get => _showUnassigned;
        private set => SetProperty(ref _showUnassigned, value);
    }

    public TopicRecord? SelectedTopic
    {
        get => _selectedTopic;
        private set => SetProperty(ref _selectedTopic, value);
    }

    public MessageRecord? SelectedMessage
    {
        get => _selectedMessage;
        set => SetProperty(ref _selectedMessage, value);
    }

    public KnowledgeCard? SelectedCard
    {
        get => _selectedCard;
        private set => SetProperty(ref _selectedCard, value);
    }

    public int TotalMessageCount => Messages.Count;
    public int FilteredMessageCount => FilteredMessages.Count;
    public string WorkspaceFilePath => _store.WorkspaceFilePath;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        _state = await _store.LoadAsync(cancellationToken);
        _state.Ai ??= new AiProviderSettings();

        if (string.IsNullOrWhiteSpace(_state.Ai.AnySearchScriptPath))
        {
            _state.Ai.AnySearchScriptPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                ".codex",
                "skills",
                "anysearch",
                "scripts",
                "anysearch_cli.js");
        }

        Messages.Clear();
        foreach (var message in _state.Messages)
        {
            Messages.Add(message);
        }

        Topics.Clear();
        foreach (var topic in _state.Topics.OrderBy(topic => topic.Title))
        {
            Topics.Add(topic);
        }

        Cards.Clear();
        foreach (var card in _state.Cards)
        {
            Cards.Add(card);
        }

        SelectedProvider = ProviderLabels.FromKind(_state.Ai.SelectedProvider);
        ApplyFilters();
        StatusMessage = Messages.Count == 0 ? "尚未匯入 LINE TXT" : $"已載入 {Messages.Count:N0} 則訊息";
    }

    public async Task ImportFilesAsync(IEnumerable<string> filePaths, CancellationToken cancellationToken = default)
    {
        IsBusy = true;
        try
        {
            var existingIds = _state.Messages.Select(message => message.Id).ToHashSet(StringComparer.Ordinal);
            var imported = 0;
            var skipped = 0;

            foreach (var filePath in filePaths.Where(File.Exists))
            {
                var parsed = await Task.Run(() => _parser.ParseFile(filePath), cancellationToken);
                foreach (var message in parsed)
                {
                    if (!existingIds.Add(message.Id))
                    {
                        skipped++;
                        continue;
                    }

                    _state.Messages.Add(message);
                    Messages.Add(message);
                    imported++;
                }
            }

            ApplyFilters();
            await SaveAsync(cancellationToken);
            StatusMessage = $"匯入完成：新增 {imported:N0} 則，略過重複 {skipped:N0} 則";
        }
        catch (Exception ex)
        {
            StatusMessage = $"匯入失敗：{ex.Message}";
            throw;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public void SetTopicFilter(TopicRecord? topic)
    {
        SelectedTopic = topic;
        ShowUnassigned = false;
        SelectedCard = topic is null ? null : GetOrCreateDraftCard(topic, addToWorkspace: false);
        ApplyFilters();
    }

    public void SetUnassignedFilter()
    {
        SelectedTopic = null;
        ShowUnassigned = true;
        SelectedCard = null;
        ApplyFilters();
    }

    public void ClearTopicFilter()
    {
        SelectedTopic = null;
        ShowUnassigned = false;
        SelectedCard = null;
        ApplyFilters();
    }

    public async Task<TopicRecord?> CreateTopicAsync(string title, IEnumerable<MessageRecord> selectedMessages, CancellationToken cancellationToken = default)
    {
        var messages = selectedMessages.Where(message => message is not null).DistinctBy(message => message.Id).ToList();
        if (messages.Count == 0)
        {
            StatusMessage = "請先在中間訊息區選取至少一則訊息";
            return null;
        }

        title = string.IsNullOrWhiteSpace(title)
            ? $"未命名主題 {DateTime.Now:yyyy-MM-dd HH:mm}"
            : title.Trim();

        var topic = new TopicRecord
        {
            Title = title,
            Description = "由 LINE 訊息建立的主題候選",
            MessageIds = messages.Select(message => message.Id).ToList(),
            FirstMessageAt = messages.Min(message => message.Timestamp),
            LastMessageAt = messages.Max(message => message.Timestamp),
        };

        foreach (var message in messages)
        {
            if (!message.TopicIds.Contains(topic.Id, StringComparer.Ordinal))
            {
                message.TopicIds.Add(topic.Id);
            }
        }

        _state.Topics.Add(topic);
        Topics.Add(topic);
        SetTopicFilter(topic);
        await SaveAsync(cancellationToken);
        StatusMessage = $"已建立主題「{topic.Title}」，包含 {topic.MessageCount:N0} 則訊息";
        return topic;
    }

    public async Task SearchLawAsync(CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(LawQuery))
        {
            StatusMessage = "請先輸入法規搜尋關鍵字";
            return;
        }

        IsBusy = true;
        LawResults.Clear();
        try
        {
            var service = new AnySearchService(_state.Ai);
            var results = await service.SearchAsync(LawQuery.Trim(), cancellationToken);
            foreach (var result in results)
            {
                LawResults.Add(result);
            }

            StatusMessage = $"法規搜尋完成：取得 {LawResults.Count:N0} 筆結果；請優先檢查官方來源";
        }
        catch (Exception ex)
        {
            StatusMessage = $"法規搜尋失敗：{ex.Message}";
            throw;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task GenerateDraftAsync(IEnumerable<MessageRecord> selectedMessages, CancellationToken cancellationToken = default)
    {
        var evidence = GetEvidenceMessages(selectedMessages).ToList();
        if (evidence.Count == 0)
        {
            StatusMessage = "請先選取訊息，或先建立並選取一個主題";
            return;
        }

        IsBusy = true;
        try
        {
            var providerKind = ProviderLabels.ToKind(SelectedProvider);
            var provider = AiProviderFactory.Create(providerKind, _state.Ai);
            var prompt = BuildDraftPrompt(evidence);
            var output = await provider.GenerateDraftAsync(prompt, cancellationToken);

            var card = SelectedTopic is null
                ? new KnowledgeCard { Title = "LINE 經驗整理草稿" }
                : GetOrCreateDraftCard(SelectedTopic, addToWorkspace: true);

            card.Title = ExtractTitle(output) ?? SelectedTopic?.Title ?? "LINE 經驗整理草稿";
            card.Summary = output.Trim();
            card.VerifiedContent = ExtractSection(output, "已查證內容", "待查證", "來源") ?? string.Empty;
            card.UnverifiedContent = ExtractSection(output, "待查證", "來源") ?? "尚未完成官方法規查證。";
            card.Sources = ExtractSection(output, "來源") ?? string.Empty;
            card.Status = "待查證";
            card.Provider = provider.DisplayName;
            card.VerifiedAt = string.Empty;
            card.EvidenceMessageIds = evidence.Select(message => message.Id).ToList();
            SelectedCard = card;

            if (!_state.Cards.Any(existing => existing.Id == card.Id))
            {
                _state.Cards.Add(card);
                Cards.Add(card);
            }

            await SaveAsync(cancellationToken);
            StatusMessage = $"已使用 {provider.DisplayName} 產生草稿；目前狀態仍是待查證";
        }
        catch (Exception ex)
        {
            StatusMessage = $"產生草稿失敗：{ex.Message}";
            throw;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task SaveCardAsync(CancellationToken cancellationToken = default)
    {
        if (SelectedCard is null)
        {
            StatusMessage = "目前沒有可儲存的知識卡片";
            return;
        }

        if (!_state.Cards.Any(card => card.Id == SelectedCard.Id))
        {
            _state.Cards.Add(SelectedCard);
            Cards.Add(SelectedCard);
        }

        await SaveAsync(cancellationToken);
        StatusMessage = $"卡片「{SelectedCard.Title}」已儲存";
    }

    public Task SaveAsync(CancellationToken cancellationToken = default)
    {
        return _store.SaveAsync(_state, cancellationToken);
    }

    private void ApplyFilters()
    {
        var query = SearchText.Trim();
        var topicIds = SelectedTopic?.MessageIds.ToHashSet(StringComparer.Ordinal);

        var filtered = _state.Messages
            .Where(message => !ShowUnassigned || message.TopicIds.Count == 0)
            .Where(message => topicIds is null || topicIds.Contains(message.Id))
            .Where(message => string.IsNullOrWhiteSpace(query)
                || message.Text.Contains(query, StringComparison.OrdinalIgnoreCase)
                || message.Sender.Contains(query, StringComparison.OrdinalIgnoreCase)
                || message.ChatName.Contains(query, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(message => message.Timestamp ?? DateTime.MinValue)
            .Take(5000)
            .ToList();

        FilteredMessages.Clear();
        foreach (var message in filtered)
        {
            FilteredMessages.Add(message);
        }

        OnPropertyChanged(nameof(TotalMessageCount));
        OnPropertyChanged(nameof(FilteredMessageCount));
    }

    private IEnumerable<MessageRecord> GetEvidenceMessages(IEnumerable<MessageRecord> selectedMessages)
    {
        if (SelectedTopic is not null)
        {
            var ids = SelectedTopic.MessageIds.ToHashSet(StringComparer.Ordinal);
            return _state.Messages.Where(message => ids.Contains(message.Id)).OrderBy(message => message.Timestamp);
        }

        return selectedMessages.DistinctBy(message => message.Id).OrderBy(message => message.Timestamp);
    }

    private static string BuildDraftPrompt(IReadOnlyList<MessageRecord> evidence)
    {
        var builder = new StringBuilder();
        builder.AppendLine("你是台灣建築法規知識庫的整理助手。請把以下 LINE 社群訊息整理成繁體中文經驗卡片。");
        builder.AppendLine("社群說法不得直接寫成法規結論；未有官方來源者，請放入待查證。不要補造法條、數字或縣市規定。");
        builder.AppendLine("請依下列標題輸出：標題、經驗摘要、已查證內容、待查證、來源。");
        builder.AppendLine("保留不同意見與縣市差異，並指出需要向哪個主管機關確認。");
        builder.AppendLine();
        builder.AppendLine("訊息證據：");

        foreach (var message in evidence.Take(120))
        {
            var text = message.Text.Length > 1600 ? message.Text[..1600] + "…" : message.Text;
            builder.AppendLine($"{message.DisplayTime}｜{message.Sender}｜{text}");
        }

        if (evidence.Count > 120)
        {
            builder.AppendLine($"（其餘 {evidence.Count - 120:N0} 則訊息未送出，請以原始訊息查閱。）");
        }

        return builder.ToString();
    }

    private KnowledgeCard GetOrCreateDraftCard(TopicRecord topic, bool addToWorkspace)
    {
        var card = _state.Cards.FirstOrDefault(existing => existing.TopicId == topic.Id);
        if (card is not null)
        {
            return card;
        }

        card = new KnowledgeCard
        {
            TopicId = topic.Id,
            Title = topic.Title,
            EvidenceMessageIds = topic.MessageIds.ToList(),
            Status = "待查證",
        };

        if (addToWorkspace)
        {
            _state.Cards.Add(card);
            Cards.Add(card);
        }

        return card;
    }

    private static string? ExtractTitle(string output)
    {
        var line = output.Split('\n').Select(value => value.Trim()).FirstOrDefault(value =>
            value.StartsWith("標題：", StringComparison.Ordinal)
            || value.StartsWith("標題:", StringComparison.Ordinal));
        return line?.Split(['：', ':'], 2).Last().Trim();
    }

    private static string? ExtractSection(string output, params string[] headings)
    {
        var lines = output.Replace("\r", string.Empty).Split('\n');
        foreach (var heading in headings)
        {
            var index = Array.FindIndex(lines, line => line.TrimStart().StartsWith(heading + "：", StringComparison.Ordinal)
                || line.TrimStart().StartsWith(heading + ":", StringComparison.Ordinal));
            if (index < 0)
            {
                continue;
            }

            var content = new List<string>();
            for (var i = index + 1; i < lines.Length; i++)
            {
                var trimmed = lines[i].Trim();
                if (trimmed.EndsWith("：", StringComparison.Ordinal) || trimmed.EndsWith(":", StringComparison.Ordinal))
                {
                    break;
                }

                content.Add(lines[i]);
            }

            return string.Join(Environment.NewLine, content).Trim();
        }

        return null;
    }
}

public static class ProviderLabels
{
    public const string Local = "本機整理";
    public const string Codex = "Codex（ChatGPT 登入）";
    public const string Claude = "Claude（訂閱登入）";

    public static AiProviderKind ToKind(string label) => label switch
    {
        Codex => AiProviderKind.CodexSubscription,
        Claude => AiProviderKind.ClaudeSubscription,
        _ => AiProviderKind.Local,
    };

    public static string FromKind(AiProviderKind kind) => kind switch
    {
        AiProviderKind.CodexSubscription => Codex,
        AiProviderKind.ClaudeSubscription => Claude,
        _ => Local,
    };
}
