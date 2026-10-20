using System.Text.Json;
using LineKnowledgeManager.Models;

namespace LineKnowledgeManager.Services;

public interface IAiProvider
{
    string DisplayName { get; }
    Task<string> GenerateDraftAsync(string prompt, CancellationToken cancellationToken = default);
}

public sealed class LocalDraftProvider : IAiProvider
{
    public string DisplayName => "本機整理";

    public Task<string> GenerateDraftAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var lines = prompt.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(line => line.Contains('｜'))
            .Take(5)
            .ToArray();

        var evidence = lines.Length == 0 ? "已選取訊息，但尚未產生摘要。" : string.Join(Environment.NewLine, lines);
        return Task.FromResult($"經驗摘要：\n{evidence}\n\n已查證內容：\n尚未進行官方法規查證。\n\n待查證：\n請先搜尋全國法規資料庫、主管機關函釋及地方自治規定。\n\n來源：\n待補官方來源。\n");
    }
}

public sealed class CodexSubscriptionProvider : IAiProvider
{
    private const string StdinInstruction =
        "請根據 stdin 中的工作指示與訊息證據，直接輸出完整的繁體中文經驗卡片。";

    private readonly CliProcessRunner _runner;
    private readonly AiProviderSettings _settings;

    public CodexSubscriptionProvider(CliProcessRunner runner, AiProviderSettings settings)
    {
        _runner = runner;
        _settings = settings;
    }

    public string DisplayName => "Codex（ChatGPT 登入）";

    public async Task<string> GenerateDraftAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var result = await _runner.RunAsync(
            _settings.CodexCommand,
            ["-c", "service_tier=fast", "exec", "--json", "--ephemeral", "--sandbox", "read-only", "--skip-git-repo-check", StdinInstruction],
            prompt,
            cancellationToken: cancellationToken);

        if (result.ExitCode != 0)
        {
            throw new InvalidOperationException(FormatCliError(DisplayName, result));
        }

        return CliOutputParser.ExtractText(result.StandardOutput);
    }

    private static string FormatCliError(string provider, CliResult result)
    {
        var detail = string.IsNullOrWhiteSpace(result.StandardError) ? result.StandardOutput : result.StandardError;
        return $"{provider} 執行失敗：{detail.Trim()}";
    }
}

public sealed class ClaudeSubscriptionProvider : IAiProvider
{
    private readonly CliProcessRunner _runner;
    private readonly AiProviderSettings _settings;

    public ClaudeSubscriptionProvider(CliProcessRunner runner, AiProviderSettings settings)
    {
        _runner = runner;
        _settings = settings;
    }

    public string DisplayName => "Claude（訂閱登入）";

    public async Task<string> GenerateDraftAsync(string prompt, CancellationToken cancellationToken = default)
    {
        var result = await _runner.RunAsync(
            _settings.ClaudeCommand,
            ["-p", "--output-format", "json", "--no-session-persistence"],
            prompt,
            clearAnthropicApiEnvironment: true,
            cancellationToken: cancellationToken);

        if (result.ExitCode != 0)
        {
            var detail = string.IsNullOrWhiteSpace(result.StandardError) ? result.StandardOutput : result.StandardError;
            throw new InvalidOperationException($"{DisplayName} 執行失敗：{detail.Trim()}");
        }

        return CliOutputParser.ExtractText(result.StandardOutput);
    }
}

public static class AiProviderFactory
{
    public static IAiProvider Create(AiProviderKind kind, AiProviderSettings settings)
    {
        var runner = new CliProcessRunner();
        return kind switch
        {
            AiProviderKind.CodexSubscription => new CodexSubscriptionProvider(runner, settings),
            AiProviderKind.ClaudeSubscription => new ClaudeSubscriptionProvider(runner, settings),
            _ => new LocalDraftProvider(),
        };
    }
}

public static class CliOutputParser
{
    public static string ExtractText(string output)
    {
        if (string.IsNullOrWhiteSpace(output))
        {
            return string.Empty;
        }

        var jsonTextParts = new List<string>();
        var plainTextParts = new List<string>();
        var parsedJson = false;
        foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            try
            {
                using var document = JsonDocument.Parse(line);
                parsedJson = true;
                CollectOutputText(document.RootElement, jsonTextParts);
            }
            catch (JsonException)
            {
                plainTextParts.Add(line.Trim());
            }
        }

        var result = string.Join(
            Environment.NewLine,
            jsonTextParts.Distinct(StringComparer.Ordinal).Where(text => !string.IsNullOrWhiteSpace(text)));
        if (!string.IsNullOrWhiteSpace(result))
        {
            return result;
        }

        if (!parsedJson)
        {
            return output.Trim();
        }

        return string.Join(
            Environment.NewLine,
            plainTextParts.Distinct(StringComparer.Ordinal).Where(text => !string.IsNullOrWhiteSpace(text)));
    }

    private static void CollectOutputText(JsonElement element, ICollection<string> results)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var child in element.EnumerateArray())
            {
                CollectOutputText(child, results);
            }

            return;
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        // Claude's --output-format json returns a result envelope. Do not
        // expose metadata such as subtype, stop_reason, or session_id.
        if (TryGetString(element, "result", out var result))
        {
            AddText(results, result);
            return;
        }

        // Codex --json emits JSONL events; the final answer is an
        // item.completed event whose item is an agent_message.
        if (element.TryGetProperty("item", out var item))
        {
            CollectMessageText(item, results);
            return;
        }

        if (element.TryGetProperty("message", out var message))
        {
            CollectMessageText(message, results);
            return;
        }

        if (TryGetString(element, "text", out var text))
        {
            AddText(results, text);
            return;
        }

        if (TryGetString(element, "output", out var output))
        {
            AddText(results, output);
            return;
        }

        if (element.TryGetProperty("content", out var content))
        {
            CollectContentText(content, results);
        }
    }

    private static void CollectMessageText(JsonElement element, ICollection<string> results)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return;
        }

        if (TryGetString(element, "text", out var text))
        {
            AddText(results, text);
            return;
        }

        if (element.TryGetProperty("content", out var content))
        {
            CollectContentText(content, results);
        }
    }

    private static void CollectContentText(JsonElement element, ICollection<string> results)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            foreach (var child in element.EnumerateArray())
            {
                CollectContentText(child, results);
            }

            return;
        }

        if (element.ValueKind == JsonValueKind.Object && TryGetString(element, "text", out var text))
        {
            AddText(results, text);
        }
    }

    private static bool TryGetString(JsonElement element, string propertyName, out string value)
    {
        if (element.TryGetProperty(propertyName, out var property)
            && property.ValueKind == JsonValueKind.String)
        {
            value = property.GetString() ?? string.Empty;
            return true;
        }

        value = string.Empty;
        return false;
    }

    private static void AddText(ICollection<string> results, string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            results.Add(value.Trim());
        }
    }
}
