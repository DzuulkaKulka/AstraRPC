using System.Text;

record Card(string App, int ProcessId, string Details, string State)
{
    static string Line(Presence p, bool project, bool limit)
    {
        var info = p.State(limit);
        var text = info.Length == 0 ? p.App : $"{p.App} · {info}";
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

    public static Card[] Format(Presence[] items, bool project, bool limit, bool separate)
    {
        if (items.Length == 2 && !separate)
        {
            var codex = items.Single(p => p.App == "Codex");
            var claude = items.Single(p => p.App == "Claude Code");
            return [new(codex.App, codex.ProcessId, Line(codex,project,limit), Line(claude,project,limit))];
        }
        return items.Select(p => new Card(p.App,p.ProcessId,p.Details(project),
            p.State(limit) is {Length: > 0} text ? text : "W użyciu")).ToArray();
    }
}
