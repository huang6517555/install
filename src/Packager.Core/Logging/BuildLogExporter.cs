using System.Text;
using System.Text.Json;
using Packager.Core.Diagnostics;

namespace Packager.Core.Logging;

public sealed class BuildLogExporter
{
    public void Export(BuildLogDocument document, string directory)
    {
        Directory.CreateDirectory(directory);
        var entries = document.Entries.Select(entry => entry with { Message = SensitiveDataRedactor.Redact(entry.Message), Raw = entry.Raw is null ? null : SensitiveDataRedactor.Redact(entry.Raw) }).ToArray();
        File.WriteAllText(Path.Combine(directory, $"{document.BuildId}.jsonl"), string.Join(Environment.NewLine, entries.Select(entry => JsonSerializer.Serialize(entry))) + Environment.NewLine, new UTF8Encoding(false));
        var markdown = new StringBuilder().AppendLine($"# 构建日志 {document.BuildId}").AppendLine().AppendLine($"开始：{document.StartedAt:O}").AppendLine($"结束：{document.FinishedAt:O}").AppendLine().AppendLine("| 时间 | 阶段 | 级别 | 进度 | 消息 |").AppendLine("|---|---|---|---:|---|");
        foreach (var entry in entries) markdown.AppendLine($"| {entry.Timestamp:O} | {entry.Stage} | {entry.Level} | {entry.Progress} | {entry.Message.Replace("|", "\\|", StringComparison.Ordinal)} |");
        File.WriteAllText(Path.Combine(directory, $"{document.BuildId}.md"), markdown.ToString(), new UTF8Encoding(false));
    }
}
