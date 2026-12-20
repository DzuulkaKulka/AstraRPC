using System.Text.Json;
using System.Text.RegularExpressions;

record Template(string Details, string State);

record Settings(bool Project = false, bool Limit = true, bool Both = true, bool Separate = false,
    bool Paused = false, string? Preferred = null, string[]? Order = null, bool Idle = false,
    int Minutes = 10, Dictionary<string,Template>? Templates = null)
{
    internal static readonly string FileName = Path.Combine(Sessions.Store,"settings.json");
    internal static readonly string Pending = Path.Combine(Sessions.Store,"setup-pending");
    internal static readonly string[] Apps = ["Codex","Claude Code","ChatGPT","Cursor","Antigravity","OpenBot"];
    public static Settings Read()
    {
        if (File.Exists(FileName)) return Parse(File.ReadAllText(FileName));
        bool Flag(string name) => File.Exists(Path.Combine(Sessions.Store,name));
        return new(Project:Flag("show-project"), Limit:!Flag("hide-limit"),
            Both:!OperatingSystem.IsWindows() || Flag("show-both") || !File.Exists(Path.Combine(Sessions.Store,"status.txt")),
            Separate:Flag("separate-cards"));
    }

    public static Settings Parse(string json)
    {
        var s = JsonSerializer.Deserialize<Settings>(json) ?? throw new JsonException();
        if (s.Order is {Length:5} old && !Apps.Take(5).Except(old).Any())
            s=s with {Order=[..old,"OpenBot"]};
        if (s.Minutes is < 1 or > 240 || s.Preferred != null && !Apps.Contains(s.Preferred)
            || s.Order != null && (s.Order.Length != Apps.Length || Apps.Except(s.Order).Any()))
            throw new JsonException("Invalid priority or idle timeout.");
        if (s.Templates != null)
            foreach (var (key,t) in s.Templates)
                if ((!Apps.Contains(key) && key != "Combined") || t == null || !Valid(t.Details) || !Valid(t.State))
                    throw new JsonException("Check your placeholders and line lengths.");
        return s;
    }

    static bool Valid(string? text) => text is {Length: <= 256} && !text.Any(char.IsControl)
        && !Regex.IsMatch(Card.Tokens.Replace(text,""),"[{}]");

    public void Save()
    {
        Directory.CreateDirectory(Sessions.Store);
        var temp = FileName + "." + Guid.NewGuid().ToString("N");
        File.WriteAllText(temp,JsonSerializer.Serialize(this,new JsonSerializerOptions{WriteIndented=true}));
        File.Move(temp,FileName,true);
    }

    public Presence[] Detect() => Sessions.Detect(Preferred,Both,Order);
    public Card[] Render(Presence[] items) => Card.Format(items,Project,Limit,Separate,Templates);
}
