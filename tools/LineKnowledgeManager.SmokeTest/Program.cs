using LineKnowledgeManager.Services;
using LineKnowledgeManager.Models;

if (args.Length > 0 && args[0].Equals("--cli-smoke", StringComparison.OrdinalIgnoreCase))
{
    var command = args.Length > 1 ? args[1] : "codex";
    var result = await new CliProcessRunner().RunAsync(command, ["--version"]);
    Console.WriteLine($"cli_command={command}");
    Console.WriteLine($"cli_exit_code={result.ExitCode}");
    Console.WriteLine($"cli_stdout={result.StandardOutput.Trim()}");
    Console.WriteLine($"cli_stderr={result.StandardError.Trim()}");
    return result.ExitCode;
}

if (args.Length > 0 && args[0].Equals("--parser-smoke", StringComparison.OrdinalIgnoreCase))
{
    const string claudeEnvelope = "{\"type\":\"result\",\"subtype\":\"success\",\"stop_reason\":\"end_turn\",\"result\":\"標題：測試\\n經驗摘要：乾淨內容\",\"session_id\":\"session-id\"}";
    const string codexEvent = "{\"type\":\"item.completed\",\"item\":{\"type\":\"agent_message\",\"text\":\"標題：Codex 測試\"}}";
    var claudeText = CliOutputParser.ExtractText(claudeEnvelope);
    var codexText = CliOutputParser.ExtractText(codexEvent);
    Console.WriteLine($"claude_parser={claudeText.Replace(Environment.NewLine, "\\n", StringComparison.Ordinal)}");
    Console.WriteLine($"codex_parser={codexText}");

    if (claudeText.Contains("end_turn", StringComparison.Ordinal)
        || claudeText.Contains("session-id", StringComparison.Ordinal)
        || !codexText.Equals("標題：Codex 測試", StringComparison.Ordinal))
    {
        Console.Error.WriteLine("CLI 輸出 parser smoke test 失敗。");
        return 1;
    }

    Console.WriteLine("CLI 輸出 parser smoke test 通過。");
    return 0;
}

if (args.Length > 0 && args[0].Equals("--codex-draft-smoke", StringComparison.OrdinalIgnoreCase))
{
    var settings = new AiProviderSettings { CodexCommand = "codex" };
    var provider = new CodexSubscriptionProvider(new CliProcessRunner(), settings);
    var output = await provider.GenerateDraftAsync(
        "請只輸出兩行，不要說明：\n標題：Codex 整合測試\n經驗摘要：stdin 傳送成功");
    Console.WriteLine(output.Trim());
    return string.IsNullOrWhiteSpace(output) ? 1 : 0;
}

if (args.Length < 1)
{
    Console.Error.WriteLine("用法：dotnet run --project tools/LineKnowledgeManager.SmokeTest -- <LINE TXT 路徑>");
    Console.Error.WriteLine("或：dotnet run --project tools/LineKnowledgeManager.SmokeTest -- --cli-smoke [codex|claude]");
    Console.Error.WriteLine("或：dotnet run --project tools/LineKnowledgeManager.SmokeTest -- --parser-smoke");
    Console.Error.WriteLine("或：dotnet run --project tools/LineKnowledgeManager.SmokeTest -- --codex-draft-smoke");
    return 2;
}

var path = args[0];
if (!File.Exists(path))
{
    Console.Error.WriteLine($"找不到測試檔案：{path}");
    return 3;
}

var records = new LineTextParser().ParseFile(path);
var withTimestamp = records.Count(record => record.Timestamp is not null);
var multiline = records.Count(record => record.Text.Contains(Environment.NewLine, StringComparison.Ordinal));
var system = records.Count(record => record.IsSystem);
var uniqueIds = records.Select(record => record.Id).Distinct(StringComparer.Ordinal).Count();

Console.WriteLine($"records={records.Count}");
Console.WriteLine($"with_timestamp={withTimestamp}");
Console.WriteLine($"multiline={multiline}");
Console.WriteLine($"system={system}");
Console.WriteLine($"unique_ids={uniqueIds}");
Console.WriteLine($"first={records.FirstOrDefault()?.DisplayTime}");
Console.WriteLine($"last={records.LastOrDefault()?.DisplayTime}");

if (records.Count == 0 || withTimestamp == 0 || uniqueIds != records.Count)
{
    Console.Error.WriteLine("解析 smoke test 失敗：沒有取得有效且唯一的訊息。");
    return 1;
}

Console.WriteLine("解析 smoke test 通過。");

if (args.Length > 1)
{
    var settings = new AiProviderSettings
    {
        AnySearchScriptPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            ".codex",
            "skills",
            "anysearch",
            "scripts",
            "anysearch_cli.js"),
    };
    var searchResults = await new AnySearchService(settings).SearchAsync(args[1]);
    Console.WriteLine($"anysearch_results={searchResults.Count}");
    foreach (var result in searchResults.Take(3))
    {
        Console.WriteLine($"result={result.Title}|{result.Url}");
    }
}

return 0;
