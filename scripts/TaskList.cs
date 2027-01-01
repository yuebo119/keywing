using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

internal static class Program
{
    private const string TaskPattern = @"^(?<indent>\s*)-\s\[(?<state>[ xX])\]\s\*\*(?<id>[A-Za-z][A-Za-z0-9]*-\d+)\*\*\s(?<text>.+)$";
    private const string DoneSuffixPattern = @"\s*（完成 \d{4}-\d{2}-\d{2}）\s*$";
    private const string ProgressPattern = @"<!-- progress:start -->.*?<!-- progress:end -->";

    private static int Main(string[] args)
    {
        var positional = new List<string>();
        string? file = null;

        for (var i = 0; i < args.Length; i++)
        {
            if (args[i] == "--")
            {
                continue;
            }

            if (args[i] == "--file")
            {
                if (i + 1 >= args.Length)
                {
                    Console.Error.WriteLine("--file 需要路径参数");
                    return 1;
                }

                file = args[++i];
                continue;
            }

            positional.Add(args[i]);
        }

        file ??= FindTasksFile();
        if (file is null || !File.Exists(file))
        {
            Console.Error.WriteLine("找不到 docs/tasks.md（请在仓库根目录运行，或使用 --file 指定路径）");
            return 1;
        }

        var command = positional.Count == 0 ? "stats" : positional[0];
        var ids = positional.Skip(1).ToList();

        return command switch
        {
            "stats" => Stats(file),
            "list" => List(file, ids.FirstOrDefault()),
            "next" => Next(file),
            "done" => SetState(file, ids, true),
            "undone" => SetState(file, ids, false),
            "sync" => Sync(file),
            "verify" => Verify(file),
            "help" or "--help" or "-h" => Help(),
            _ => Unknown(command),
        };
    }

    private static string? FindTasksFile()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir is not null)
        {
            var candidate = Path.Combine(dir.FullName, "docs", "tasks.md");
            if (File.Exists(candidate))
            {
                return candidate;
            }

            dir = dir.Parent;
        }

        return null;
    }

    private static int Help()
    {
        Console.WriteLine("用法：dotnet run scripts/TaskList.cs -- <command> [args] [--file docs/tasks.md]");
        Console.WriteLine("  done <ID>...    标记任务为已完成并刷新进度表");
        Console.WriteLine("  undone <ID>...  撤销完成状态");
        Console.WriteLine("  sync            只刷新进度表（不改勾选状态）");
        Console.WriteLine("  verify          校验编号唯一、格式与进度表一致");
        Console.WriteLine("  stats           输出总体进度与分组统计");
        Console.WriteLine("  list [分组]     列出任务（可按 M0/M1/X 过滤）");
        Console.WriteLine("  next            输出下一个未完成任务");
        return 0;
    }

    private static int Unknown(string command)
    {
        Console.Error.WriteLine($"未知命令：{command}");
        return Help() == 0 ? 1 : 1;
    }

    private static int Stats(string path)
    {
        var text = File.ReadAllText(path);
        var items = ParseItems(text);
        PrintSummary(items);
        return 0;
    }

    private static int List(string path, string? group)
    {
        var items = ParseItems(File.ReadAllText(path));
        foreach (var item in items)
        {
            if (group is not null && !string.Equals(item.Group, group, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            Console.WriteLine($"[{(item.Done ? "x" : " ")}] {item.Id} {item.Title}");
        }

        return 0;
    }

    private static int Next(string path)
    {
        var items = ParseItems(File.ReadAllText(path));
        var next = items.FirstOrDefault(static item => !item.Done);
        if (next is null)
        {
            Console.WriteLine("全部任务已完成。");
            return 0;
        }

        Console.WriteLine($"{next.Id} {next.Title}");
        return 0;
    }

    private static int Sync(string path)
    {
        var raw = File.ReadAllText(path).Replace("\r\n", "\n");
        var updated = UpdateProgressBlock(raw, ParseItems(raw));
        WriteAtomic(path, updated);
        PrintSummary(ParseItems(updated));
        return 0;
    }

    private static int SetState(string path, List<string> ids, bool done)
    {
        if (ids.Count == 0)
        {
            Console.Error.WriteLine(done ? "缺少任务 ID，例如：done M0-01" : "缺少任务 ID，例如：undone M0-01");
            return 1;
        }

        var raw = File.ReadAllText(path).Replace("\r\n", "\n");
        var lines = raw.Split('\n').ToList();
        var taskRegex = new Regex(TaskPattern, RegexOptions.Compiled);
        var suffixRegex = new Regex(DoneSuffixPattern, RegexOptions.Compiled);
        var today = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        foreach (var id in ids)
        {
            var index = FindIndex(lines, taskRegex, id);
            if (index < 0)
            {
                Console.Error.WriteLine($"未找到任务：{id}");
                return 1;
            }

            var match = taskRegex.Match(lines[index]);
            var isDone = match.Groups["state"].Value is "x" or "X";
            if (isDone == done)
            {
                Console.WriteLine($"{id} 已经是{(done ? "已完成" : "未完成")}状态，无需变更。");
                continue;
            }

            var line = lines[index];
            if (done)
            {
                line = Regex.Replace(line, @"\[ \]", "[x]", RegexOptions.None, TimeSpan.FromSeconds(1));
                line = suffixRegex.Replace(line, string.Empty).TrimEnd();
                line = $"{line}（完成 {today}）";
            }
            else
            {
                line = Regex.Replace(line, @"\[[xX]\]", "[ ]", RegexOptions.None, TimeSpan.FromSeconds(1));
                line = suffixRegex.Replace(line, string.Empty).TrimEnd();
            }

            lines[index] = line;
            Console.WriteLine($"{(done ? "已完成" : "已撤销")}：{id}");
        }

        var updated = string.Join('\n', lines);
        updated = UpdateProgressBlock(updated, ParseItems(updated));
        WriteAtomic(path, updated);
        PrintSummary(ParseItems(updated));
        return 0;
    }

    private static int FindIndex(List<string> lines, Regex taskRegex, string id)
    {
        for (var i = 0; i < lines.Count; i++)
        {
            var match = taskRegex.Match(lines[i]);
            if (match.Success && string.Equals(match.Groups["id"].Value, id, StringComparison.OrdinalIgnoreCase))
            {
                return i;
            }
        }

        return -1;
    }

    private static int Verify(string path)
    {
        var text = File.ReadAllText(path).Replace("\r\n", "\n");
        var lines = text.Split('\n');
        var taskRegex = new Regex(TaskPattern, RegexOptions.Compiled);
        var suffixRegex = new Regex(DoneSuffixPattern, RegexOptions.Compiled);
        var errors = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i];
            if (!line.TrimStart().StartsWith("- [", StringComparison.Ordinal))
            {
                continue;
            }

            var match = taskRegex.Match(line);
            if (!match.Success)
            {
                errors.Add($"第 {i + 1} 行任务格式不合法：{line}");
                continue;
            }

            var id = match.Groups["id"].Value;
            if (!seen.Add(id))
            {
                errors.Add($"第 {i + 1} 行任务编号重复：{id}");
            }

            var isDone = match.Groups["state"].Value is "x" or "X";
            var hasSuffix = suffixRegex.IsMatch(line);
            if (isDone && !hasSuffix)
            {
                errors.Add($"第 {i + 1} 行 {id} 已完成但缺少（完成 YYYY-MM-DD）");
            }

            if (!isDone && hasSuffix)
            {
                errors.Add($"第 {i + 1} 行 {id} 未完成却带完成日期");
            }
        }

        if (seen.Count == 0)
        {
            errors.Add("未解析到任何任务条目");
        }

        var items = ParseItems(text);
        var progressMatch = Regex.Match(text, ProgressPattern, RegexOptions.Singleline);
        if (!progressMatch.Success)
        {
            errors.Add("缺少 <!-- progress:start --> … <!-- progress:end --> 进度块");
        }
        else
        {
            var expected = BuildProgressBlock(items);
            if (Normalize(progressMatch.Value) != Normalize(expected))
            {
                errors.Add("进度表与任务条目不一致，请运行本脚本任一 done/undone 或手动修复进度块");
            }
        }

        if (errors.Count > 0)
        {
            foreach (var error in errors)
            {
                Console.Error.WriteLine(error);
            }

            return 1;
        }

        Console.WriteLine("verify 通过");
        PrintSummary(items);
        return 0;
    }

    private static string Normalize(string value) => value.Replace("\r\n", "\n").Trim();

    private static List<TaskItem> ParseItems(string text)
    {
        var taskRegex = new Regex(TaskPattern, RegexOptions.Compiled);
        var suffixRegex = new Regex(DoneSuffixPattern, RegexOptions.Compiled);
        var items = new List<TaskItem>();

        foreach (var line in text.Replace("\r\n", "\n").Split('\n'))
        {
            var match = taskRegex.Match(line);
            if (!match.Success)
            {
                continue;
            }

            var id = match.Groups["id"].Value;
            var title = suffixRegex.Replace(match.Groups["text"].Value, string.Empty).Trim();
            title = Regex.Replace(title, @"\s+—.*$", string.Empty, RegexOptions.None, TimeSpan.FromSeconds(1));
            items.Add(new TaskItem(
                id,
                id.Split('-')[0],
                match.Groups["state"].Value is "x" or "X",
                title));
        }

        return items;
    }

    private static string UpdateProgressBlock(string text, List<TaskItem> items)
    {
        var block = BuildProgressBlock(items);
        if (!Regex.IsMatch(text, ProgressPattern, RegexOptions.Singleline))
        {
            return text.TrimEnd() + "\n\n" + block + "\n";
        }

        return Regex.Replace(text, ProgressPattern, _ => block, RegexOptions.Singleline);
    }

    private static string BuildProgressBlock(List<TaskItem> items)
    {
        var groups = items
            .GroupBy(static item => item.Group)
            .Select(static group => new
            {
                Name = group.Key,
                Done = group.Count(static item => item.Done),
                Total = group.Count(),
            })
            .ToList();
        var done = items.Count(static item => item.Done);
        var total = items.Count;
        var percent = total == 0 ? 0 : (int)Math.Round(done * 100.0 / total, MidpointRounding.AwayFromZero);

        var builder = new StringBuilder();
        builder.AppendLine("<!-- progress:start -->");
        builder.AppendLine(FormattableString.Invariant($"进度：{done}/{total}（{percent}%）"));
        builder.AppendLine();
        builder.AppendLine("| 分组 | 已完成 | 总数 |");
        builder.AppendLine("|---|---|---|");
        foreach (var group in groups)
        {
            builder.AppendLine(FormattableString.Invariant($"| {group.Name} | {group.Done} | {group.Total} |"));
        }

        builder.Append("<!-- progress:end -->");
        return builder.ToString();
    }

    private static void PrintSummary(List<TaskItem> items)
    {
        var done = items.Count(static item => item.Done);
        var total = items.Count;
        var percent = total == 0 ? 0 : (int)Math.Round(done * 100.0 / total, MidpointRounding.AwayFromZero);
        Console.WriteLine(FormattableString.Invariant($"总进度：{done}/{total}（{percent}%）"));
        foreach (var group in items.GroupBy(static item => item.Group))
        {
            Console.WriteLine(FormattableString.Invariant($"  {group.Key}: {group.Count(static item => item.Done)}/{group.Count()}"));
        }
    }

    private static void WriteAtomic(string path, string content)
    {
        var temp = path + ".tmp";
        File.WriteAllText(temp, content, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        File.Move(temp, path, overwrite: true);
    }

    private sealed record TaskItem(string Id, string Group, bool Done, string Title);
}
