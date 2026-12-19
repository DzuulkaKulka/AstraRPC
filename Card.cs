using System.Text;
using System.Text.RegularExpressions;

record Card(string App, int ProcessId, string Details, string? State)
{
    internal static string ModelName(Presence p)
    {
        var model = p.State(false);
        model = Regex.Replace(model, @"^gpt-(\d+(?:\.\d+)?)-astra$", "GPT $1 Astra");
        return Regex.Replace(model, @"^claude-(sonnet|opus|haiku)-(\d+)-(\d+)$", m =>
            $"Claude {char.ToUpperInvariant(m.Groups[1].Value[0])}{m.Groups[1].Value[1..]} {m.Groups[2]}.{m.Groups[3]}");
    }

    static string Line(Presence p, string text, bool project)
    {
        var label = p.Details(project);
        if (label == p.App) return text;
        var suffix = label[p.App.Length..];
        var result = new StringBuilder(text);
        int bytes = Encoding.UTF8.GetByteCount(text);
        foreach (var rune in suffix.EnumerateRunes())
        {
            bytes += rune.Utf8SequenceLength;
            if (bytes > 128) break;
            result.Append(rune.ToString());
        }
        return result.ToString();
    }

    static string CombinedLine(Presence p, bool project, bool limit)
    {
        var model = ModelName(p);
        var title = model.Length == 0 ? p.App : model;
        if (p.App == "Claude Code" && !title.StartsWith("Claude",StringComparison.OrdinalIgnoreCase))
            title = "Claude · " + title;
        if (limit && p.HasLimit) title += $" · zużyto {p.Used:0.#}% limitu 5 h";
        return Line(p,title,project);
    }

    public static Card[] Format(Presence[] items, bool project, bool limit, bool separate)
    {
        if (items.Length == 2 && !separate)
        {
            var codex = items.Single(p => p.App == "Codex");
            var claude = items.Single(p => p.App == "Claude Code");
            return [new(codex.App, codex.ProcessId, CombinedLine(codex,project,limit), CombinedLine(claude,project,limit))];
        }
        return items.Select(p => {
            var model = ModelName(p);
            var details = Line(p,model.Length == 0 ? "W użyciu" : model,project);
            var state = limit && p.HasLimit ? $"Wykorzystano {p.Used:0.#}% limitu 5 h" : null;
            return new Card(p.App,p.ProcessId,details,state);
        }).ToArray();
    }
}
