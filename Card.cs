using System.Text;
using System.Text.RegularExpressions;

record Card(string App, int ProcessId, string Details, string? State)
{
    internal static string ModelName(Presence p)
        => string.Join(" · ",p.OtherModels.Prepend(p.State(false)).Select(FormatModel).Where(x=>x.Length>0));

    static string FormatModel(string model)
    {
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
        if (limit && p.HasLimit) title += $" · {p.Used:0.#}% of 5h limit used";
        return Line(p,title,project);
    }

    internal static readonly Regex Tokens = new(@"\{(?:(codex|claude)\.)?(app|model|project|limit|remaining|reset|default)\}");

    static string? Expand(string source, string? fallback, Presence primary, Presence[] items, bool project, bool limit)
    {
        var text = Tokens.Replace(source, match => {
            var p = match.Groups[1].Value switch
            {
                "codex" => items.FirstOrDefault(x => x.App == "Codex"),
                "claude" => items.FirstOrDefault(x => x.App == "Claude Code"),
                _ => primary
            };
            if (p == null) return "";
            var seconds = Math.Max(0,p.Reset - DateTimeOffset.UtcNow.ToUnixTimeSeconds());
            return match.Groups[2].Value switch
            {
                "app" => p.App,
                "model" => ModelName(p),
                "project" => p.Details(project) is var name && name != p.App ? name[(p.App.Length+3)..] : "",
                "limit" when limit && p.HasLimit => $"{p.Used:0.#}%",
                "remaining" when limit && p.HasLimit => $"{100-p.Used:0.#}%",
                "reset" when limit && p.HasLimit => $"{seconds/3600}h {seconds/60%60}m",
                "default" => fallback ?? "",
                _ => ""
            };
        }).Trim(' ','·','•','|');
        var result = new StringBuilder();
        int bytes = 0;
        foreach (var rune in text.EnumerateRunes())
        {
            bytes += rune.Utf8SequenceLength;
            if (bytes > 128) break;
            result.Append(rune.ToString());
        }
        return result.Length < 2 ? null : result.ToString();
    }

    public static Card[] Format(Presence[] items, bool project, bool limit, bool separate,
        Dictionary<string,Template>? templates = null)
    {
        var cards = Defaults(items,project,limit,separate);
        if (templates == null) return cards;
        return cards.Select(card => {
            var key = items.Length == 2 && !separate ? "Combined" : card.App;
            if (!templates.TryGetValue(key,out var t)) return card;
            var p = items.Single(x => x.App == card.App);
            return card with {
                Details = Expand(t.Details,card.Details,p,items,project,limit) ?? "Active",
                State = Expand(t.State,card.State,p,items,project,limit)
            };
        }).ToArray();
    }

    static Card[] Defaults(Presence[] items, bool project, bool limit, bool separate)
    {
        if (items.Length == 2 && !separate)
        {
            var codex = items.Single(p => p.App == "Codex");
            var claude = items.Single(p => p.App == "Claude Code");
            return [new(codex.App, codex.ProcessId, CombinedLine(codex,project,limit), CombinedLine(claude,project,limit))];
        }
        return items.Select(p => {
            var model = ModelName(p);
            if(p.App=="OpenBot") return new Card(p.App,p.ProcessId,"OpenBot",
                Expand("{model}",null,p,items,false,false));
            var details = Line(p,model.Length == 0 ? "Active" : model,project);
            var state = limit && p.HasLimit ? $"{p.Used:0.#}% of 5h limit used" : null;
            return new Card(p.App,p.ProcessId,details,state);
        }).ToArray();
    }
}
