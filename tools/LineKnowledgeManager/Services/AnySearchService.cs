using System.Text.Json;
using System.Text.RegularExpressions;
using LineKnowledgeManager.Models;

namespace LineKnowledgeManager.Services;

public sealed class AnySearchService
{
    private readonly CliProcessRunner _runner = new();
    private readonly AiProviderSettings _settings;

    public AnySearchService(AiProviderSettings settings)
    {
        _settings = settings;
    }

    public async Task<IReadOnlyList<SearchResultRecord>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        var scriptPath = _settings.AnySearchScriptPath;
        if (string.IsNullOrWhiteSpace(scriptPath) || !File.Exists(scriptPath))
        {
            throw new FileNotFoundException("找不到 AnySearch CLI；請在設定中確認 anysearch_cli.js 路徑。", scriptPath);
        }

        var result = await _runner.RunAsync(
            _settings.AnySearchNodeCommand,
            [scriptPath, "search", query, "--max_results", "8"],
            cancellationToken: cancellationToken);

        if (result.ExitCode != 0)
        {
            var detail = string.IsNullOrWhiteSpace(result.StandardError) ? result.StandardOutput : result.StandardError;
            throw new InvalidOperationException($"AnySearch 執行失敗：{detail.Trim()}");
        }

        return ParseResults(result.StandardOutput);
    }

    private static IReadOnlyList<SearchResultRecord> ParseResults(string output)
    {
        if (string.IsNullOrWhiteSpace(output))
        {
            return [];
        }

        try
        {
            using var document = JsonDocument.Parse(output);
            var candidates = FindResultArrays(document.RootElement).ToList();
            var records = candidates.SelectMany(ParseArray).Where(record => !string.IsNullOrWhiteSpace(record.Title)).ToList();
            if (records.Count > 0)
            {
                return records;
            }
        }
        catch (JsonException)
        {
            var markdownResults = ParseMarkdownResults(output);
            if (markdownResults.Count > 0)
            {
                return markdownResults;
            }
        }

        return [new SearchResultRecord
        {
            Title = "AnySearch 原始結果",
            Snippet = output.Trim(),
            Source = "AnySearch",
        }];
    }

    private static IReadOnlyList<SearchResultRecord> ParseMarkdownResults(string output)
    {
        var blocks = Regex.Split(output, @"(?=^###\s+\d+\.)", RegexOptions.Multiline);
        var results = new List<SearchResultRecord>();

        foreach (var block in blocks)
        {
            var titleMatch = Regex.Match(block, @"^###\s+\d+\.\s+(?<title>.+)$", RegexOptions.Multiline);
            if (!titleMatch.Success)
            {
                continue;
            }

            var urlMatch = Regex.Match(block, @"^[-*]\s+\*\*URL\*\*:\s*(?<url>\S+)", RegexOptions.Multiline);
            var lines = block.Split('\n')
                .Select(line => line.Trim())
                .Where(line => !string.IsNullOrWhiteSpace(line))
                .Where(line => !line.StartsWith("###", StringComparison.Ordinal))
                .Where(line => !line.StartsWith("- **URL**:", StringComparison.Ordinal));

            results.Add(new SearchResultRecord
            {
                Title = titleMatch.Groups["title"].Value.Trim(),
                Url = urlMatch.Success ? urlMatch.Groups["url"].Value.Trim() : string.Empty,
                Snippet = string.Join(" ", lines),
                Source = "AnySearch",
            });
        }

        return results;
    }

    private static IEnumerable<JsonElement> FindResultArrays(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Array)
        {
            yield return element;
            yield break;
        }

        if (element.ValueKind != JsonValueKind.Object)
        {
            yield break;
        }

        foreach (var property in element.EnumerateObject())
        {
            if (property.Value.ValueKind == JsonValueKind.Array
                && (property.Name.Contains("result", StringComparison.OrdinalIgnoreCase)
                    || property.Name.Contains("item", StringComparison.OrdinalIgnoreCase)
                    || property.Name.Contains("data", StringComparison.OrdinalIgnoreCase)))
            {
                yield return property.Value;
            }

            foreach (var nested in FindResultArrays(property.Value))
            {
                yield return nested;
            }
        }
    }

    private static IEnumerable<SearchResultRecord> ParseArray(JsonElement array)
    {
        foreach (var item in array.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object)
            {
                continue;
            }

            var title = ReadString(item, "title", "name", "headline") ?? string.Empty;
            var url = ReadString(item, "url", "link", "href") ?? string.Empty;
            var snippet = ReadString(item, "snippet", "description", "content", "text") ?? string.Empty;
            yield return new SearchResultRecord { Title = title, Url = url, Snippet = snippet, Source = "AnySearch" };
        }
    }

    private static string? ReadString(JsonElement element, params string[] names)
    {
        foreach (var name in names)
        {
            if (element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String)
            {
                return value.GetString();
            }
        }

        return null;
    }
}
