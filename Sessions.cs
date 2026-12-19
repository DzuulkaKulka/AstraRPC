using System.Diagnostics;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;

record Presence(string App, DateTime Seen, string? Project = null, string? Model = null, double? Used = null, long Reset = 0)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public int ProcessId { get; init; } = Environment.ProcessId;
    public static readonly Dictionary<string,string> Ids = new()
    {
        ["Codex"] = "1517375602662051900", ["Claude Code"] = "1521213655092428923",
        ["Antigravity"] = "1579529336346771537", ["Cursor"] = "1562085628630540318",
        ["ChatGPT"] = "1102935778570547282"
    };
    public string Details(bool show)
    {
        if (!show || string.IsNullOrWhiteSpace(Project)) return App;
        var name = Regex.Replace(Project, @"[\p{C}\\/]", "").Trim();
        while (Encoding.UTF8.GetByteCount(name) > 102) name = name[..^1];
        return name.Length == 0 ? App : $"{App} • {name}";
    }
    public bool HasLimit => Used is >= 0 and <= 100 && Reset > DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    public string State(bool showLimit = true)
    {
        var model = Model != null && Regex.IsMatch(Model, @"\A[a-zA-Z0-9][a-zA-Z0-9._ +()-]{1,70}\z") ? Model : null;
        var limit = showLimit && HasLimit ? $"Wykorzystano {Used:0.#}% limitu 5 h" : null;
        return string.Join(" · ", new[]{model,limit}.Where(x => x != null));
    }
}

static class Sessions
{
    static readonly string Home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
    static readonly string Claude = Path.Combine(Home, ".claude");
    public static readonly string Store = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "AstraRPC");
    static readonly Dictionary<string,(DateTime time, Presence? result)> cache = new();

    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out int pid);

    static JsonNode? Parse(string? line)
    {
        try { return line == null ? null : JsonNode.Parse(line); }
        catch (System.Text.Json.JsonException) { return null; }
    }

    static FileStream Open(string file) => new(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);

    public static Presence? ReadLog(FileInfo file, bool codex)
    {
        if (cache.TryGetValue(file.FullName, out var saved) && saved.time == file.LastWriteTimeUtc) return saved.result;
        Presence? Save(Presence? item)
        {
            cache[file.FullName] = (file.LastWriteTimeUtc, item);
            return item;
        }
        using var stream = Open(file.FullName);
        using var reader = new StreamReader(stream);
        string? cwd = null, model = null;
        double? used = null;
        long reset = 0;
        if (codex)
        {
            var meta = Parse(reader.ReadLine())?["payload"];
            if (meta?["source"]?.ToString() is not ("cli" or "vscode" or "exec" or "appServer")) return Save(null);
            cwd = meta["cwd"]?.ToString();
        }
        reader.DiscardBufferedData();
        var previous = saved.result;
        var offset = previous?.Model == null ? 0 : Math.Max(0, stream.Length - 2_000_000);
        if (offset > 0 && previous != null)
        {
            model = previous.Model;
            used = previous.Used;
            reset = previous.Reset;
        }
        stream.Seek(offset, SeekOrigin.Begin);
        while (reader.ReadLine() is { } line)
        {
            if (!(line.Contains("\"model\"") || line.Contains("\"rate_limits\""))) continue;
            var row = Parse(line);
            var type = row?["type"]?.ToString();
            if (codex && type == "turn_context")
            {
                model = row!["payload"]?["model"]?.ToString();
                cwd = row["payload"]?["cwd"]?.ToString() ?? cwd;
            }
            if (!codex && type == "assistant" && row!["message"]?["model"]?.ToString() is string m && m != "<synthetic>")
                model = m;
            if (codex && type == "event_msg" && row!["payload"]?["type"]?.ToString() == "token_count"
                && row["payload"]?["rate_limits"] is JsonObject limits && limits["limit_id"]?.ToString() is null or "codex")
            {
                foreach (var key in new[]{"primary","secondary"})
                    if (limits[key] is JsonObject window && window["window_minutes"]?.ToString() == "300")
                    {
                        used = window["used_percent"]?.GetValue<double>();
                        reset = window["resets_at"]?.GetValue<long>() ?? 0;
                    }
            }
        }
        return Save(new(codex ? "Codex" : "Claude Code", file.LastWriteTimeUtc,
            Path.GetFileName(cwd?.TrimEnd('\\','/')), model, used, reset));
    }

    static Presence Codex(DateTime start)
    {
        var folder = new DirectoryInfo(Path.Combine(Environment.GetEnvironmentVariable("CODEX_HOME") ?? Path.Combine(Home,".codex"), "sessions"));
        if (folder.Exists)
            foreach (var file in folder.EnumerateFiles("*.jsonl", SearchOption.AllDirectories)
                .Where(f => f.LastWriteTimeUtc >= start.AddSeconds(-3)).OrderByDescending(f => f.LastWriteTimeUtc))
                if (ReadLog(file, true) is { Model: not null } item) return item;
        return new("Codex",start);
    }

    static string Snapshot(Guid id) => Path.Combine(Store, id + ".json");
    public static void StatusLine()
    {
        var data = Parse(Console.In.ReadToEnd());
        var name = data?["model"]?["display_name"]?.ToString();
        var limit = data?["rate_limits"]?["five_hour"];
        if (Guid.TryParse(data?["session_id"]?.ToString(), out var id))
        {
            Directory.CreateDirectory(Store);
            var info = new Presence("Claude Code", DateTime.UtcNow, null, name,
                limit?["used_percentage"]?.GetValue<double>(),limit?["resets_at"]?.GetValue<long>() ?? 0);
            File.WriteAllText(Snapshot(id),System.Text.Json.JsonSerializer.Serialize(info));
            Console.WriteLine(info.State());
        }
    }

    static IEnumerable<Presence> ClaudeSessions(HashSet<int> running)
    {
        var sessions = Path.Combine(Claude,"sessions");
        if (!Directory.Exists(sessions)) yield break;
        foreach (var file in Directory.EnumerateFiles(sessions, "*.json"))
        {
            var meta = Parse(File.ReadAllText(file));
            if (!int.TryParse(meta?["pid"]?.ToString(),out var pid) || !running.Contains(pid)
                || !Guid.TryParse(meta?["sessionId"]?.ToString(),out var id)) continue;
            string cwd = meta!["cwd"]?.ToString() ?? "";
            var log = new FileInfo(Path.Combine(Claude,"projects",Regex.Replace(cwd,"[^a-zA-Z0-9]","-"),id + ".jsonl"));
            var item = log.Exists ? ReadLog(log,false)! : new Presence("Claude Code",File.GetLastWriteTimeUtc(file));
            if (File.Exists(Snapshot(id)) && Parse(File.ReadAllText(Snapshot(id))) is JsonObject snap)
                item = item with { Model = snap["Model"]?.ToString() ?? item.Model,
                    Used = snap["Used"]?.GetValue<double>(), Reset = snap["Reset"]?.GetValue<long>() ?? 0 };
            yield return item with { Project = Path.GetFileName(cwd.TrimEnd('\\','/')), ProcessId = pid };
        }
    }

    public static Presence[] Detect(string? preferred, bool both)
    {
        GetWindowThreadProcessId(GetForegroundWindow(), out int active);
        using var self = Process.GetCurrentProcess();
        var sessionId = self.SessionId;
        var apps = new List<Presence>();
        var claude = new HashSet<int>();
        var codex = new List<DateTime>();
        string? focus = null;
        foreach (var p in Process.GetProcesses())
        using (p)
        {
            try
            {
                var app = Presence.Ids.Keys.FirstOrDefault(k => p.ProcessName.Equals(k == "Claude Code" ? "claude" : k,StringComparison.OrdinalIgnoreCase));
                if (app == null || p.SessionId != sessionId) continue;
                if (p.Id == active) focus = app;
                if (app == "Codex") codex.Add(p.StartTime.ToUniversalTime());
                else if (app == "Claude Code") claude.Add(p.Id);
                else if (p.MainWindowHandle != IntPtr.Zero)
                {
                    var parts = p.MainWindowTitle.Split(" - ");
                    var project = app != "ChatGPT" && parts.Length >= 3 && parts[^1].StartsWith(app) ? parts[^2] : null;
                    apps.Add(new(app,p.StartTime.ToUniversalTime(),project));
                }
            }
            catch (Exception e) when (e is InvalidOperationException or System.ComponentModel.Win32Exception) { }
        }
        if (codex.Count > 0) apps.Add(Codex(codex.Min()));
        if (claude.Count > 0) apps.AddRange(ClaudeSessions(claude));
        return SelectActivities(apps, preferred, focus, both);
    }

    public static Presence[] SelectActivities(IEnumerable<Presence> apps, string? preferred, string? focus, bool both)
    {
        var ranked = apps.OrderByDescending(a => a.App == preferred)
            .ThenByDescending(a => a.App is "Codex" or "Claude Code")
            .ThenByDescending(a => a.App == focus).ThenByDescending(a => a.Seen)
            .DistinctBy(a => a.App).ToArray();
        if (both && ranked.FirstOrDefault()?.App is "Codex" or "Claude Code")
            return ranked.Where(a => a.App is "Codex" or "Claude Code").ToArray();
        return ranked.Take(1).ToArray();
    }
}

