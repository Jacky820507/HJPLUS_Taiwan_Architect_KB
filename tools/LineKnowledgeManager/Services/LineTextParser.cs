using System.Text;
using System.Text.RegularExpressions;
using LineKnowledgeManager.Models;

namespace LineKnowledgeManager.Services;

public sealed class LineTextParser
{
    private static readonly Regex DateRegex = new(
        @"^(?<year>\d{4})[./-](?<month>\d{1,2})[./-](?<day>\d{1,2})(?:\s|$)",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex MessageRegex = new(
        @"^(?<time>\d{1,2}:\d{2})\s+(?<rest>.*)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly Regex SystemRegex = new(
        @"^(?<sender>.+?)(?<event>已加入聊天|加入聊天|離開聊天|已收回訊息)$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly string[] AttachmentMarkers = ["圖片", "貼圖", "影片", "檔案", "語音訊息"];

    public IReadOnlyList<MessageRecord> ParseFile(string filePath)
    {
        var sourceName = Path.GetFileName(filePath);
        var chatName = Path.GetFileNameWithoutExtension(filePath);
        var messages = new List<MessageRecord>();
        DateTime? currentDate = null;
        MessageRecord? current = null;
        var lineNumber = 0;

        foreach (var line in ReadLines(filePath))
        {
            lineNumber++;

            var dateMatch = DateRegex.Match(line.Trim());
            if (dateMatch.Success && int.TryParse(dateMatch.Groups["year"].Value, out var year)
                && int.TryParse(dateMatch.Groups["month"].Value, out var month)
                && int.TryParse(dateMatch.Groups["day"].Value, out var day))
            {
                FlushCurrent(messages, current);
                current = null;
                currentDate = new DateTime(year, month, day);
                continue;
            }

            var messageMatch = MessageRegex.Match(line);
            if (messageMatch.Success)
            {
                FlushCurrent(messages, current);

                var timeText = messageMatch.Groups["time"].Value;
                var rest = messageMatch.Groups["rest"].Value.Trim();
                var parsed = SplitSenderAndText(rest);
                var timestamp = ParseTimestamp(currentDate, timeText);

                current = new MessageRecord
                {
                    SourcePath = filePath,
                    SourceName = sourceName,
                    SourceLine = lineNumber,
                    ChatName = chatName,
                    Timestamp = timestamp,
                    Sender = parsed.Sender,
                    Text = parsed.Text,
                    IsSystem = parsed.IsSystem,
                    HasAttachment = ContainsAttachmentMarker(parsed.Text),
                };

                current.Id = MessageFingerprint.Create(current);
                continue;
            }

            if (current is not null)
            {
                current.Text = string.IsNullOrEmpty(current.Text)
                    ? line
                    : current.Text + Environment.NewLine + line;
                current.HasAttachment |= ContainsAttachmentMarker(line);
                current.Id = MessageFingerprint.Create(current);
            }
        }

        FlushCurrent(messages, current);
        return messages;
    }

    private static IEnumerable<string> ReadLines(string path)
    {
        using var reader = new StreamReader(path, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            yield return line;
        }
    }

    private static void FlushCurrent(ICollection<MessageRecord> messages, MessageRecord? current)
    {
        if (current is null)
        {
            return;
        }

        current.Text = current.Text.TrimEnd();
        current.Id = MessageFingerprint.Create(current);
        messages.Add(current);
    }

    private static (string Sender, string Text, bool IsSystem) SplitSenderAndText(string rest)
    {
        var systemMatch = SystemRegex.Match(rest);
        if (systemMatch.Success)
        {
            return (
                systemMatch.Groups["sender"].Value.Trim(),
                systemMatch.Groups["event"].Value.Trim(),
                true);
        }

        var separator = rest.IndexOf(' ');
        if (separator < 0)
        {
            return (rest, string.Empty, false);
        }

        return (
            rest[..separator].Trim(),
            rest[(separator + 1)..].Trim(),
            false);
    }

    private static DateTime? ParseTimestamp(DateTime? date, string timeText)
    {
        if (date is null || !TimeSpan.TryParse(timeText, out var time))
        {
            return null;
        }

        return date.Value.Date.Add(time);
    }

    private static bool ContainsAttachmentMarker(string text)
    {
        return AttachmentMarkers.Any(text.Contains);
    }
}

public static class MessageFingerprint
{
    public static string Create(MessageRecord message)
    {
        var source = string.Join("|", message.SourcePath, message.SourceLine, message.Timestamp?.ToString("O"), message.Sender, message.Text);
        var bytes = Encoding.UTF8.GetBytes(source);
        return Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
    }
}
