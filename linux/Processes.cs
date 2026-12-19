using System.Diagnostics;

static partial class Sessions
{
    static string? Uid(int pid) => File.ReadLines($"/proc/{pid}/status")
        .FirstOrDefault(line => line.StartsWith("Uid:"))?.Split('\t').ElementAtOrDefault(1);

    static string AppName(Process process)
    {
        var name = process.ProcessName.ToLowerInvariant();
        if (name is not ("node" or "nodejs")) return name;
        var script = File.ReadAllText($"/proc/{process.Id}/cmdline").Split('\0',3).ElementAtOrDefault(1);
        return script switch
        {
            string s when s.EndsWith("/@anthropic-ai/claude-code/cli.js") => "claude",
            string s when s.EndsWith("/@openai/codex/bin/codex.js") => "codex",
            _ => ""
        };
    }

    static Presence[] DetectLinux(string? preferred, bool both)
    {
        var uid = Uid(Environment.ProcessId) ?? throw new IOException("Brak UID");
        var apps = new List<Presence>();
        var claude = new HashSet<int>();
        var codex = new List<DateTime>();
        foreach (var process in Process.GetProcesses())
        using (process)
        {
            try
            {
                if (Uid(process.Id) != uid) continue;
                var name = AppName(process);
                if (name == "codex") codex.Add(process.StartTime.ToUniversalTime());
                else if (name == "claude") claude.Add(process.Id);
                else if (name is "cursor" or "antigravity" or "chatgpt")
                {
                    var app = Presence.Ids.Keys.Single(k => k.Equals(name,StringComparison.OrdinalIgnoreCase));
                    apps.Add(new(app,process.StartTime.ToUniversalTime()));
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidOperationException
                or System.ComponentModel.Win32Exception) { /* Process exited or /proc access restricted. */ }
        }
        if (codex.Count > 0) apps.Add(Codex(codex.Min()));
        if (claude.Count > 0)
        {
            var sessions = ClaudeSessions(claude).ToArray();
            if (sessions.Length == 0) apps.Add(new("Claude Code",DateTime.UnixEpoch));
            else apps.AddRange(sessions);
        }
        return SelectActivities(apps,preferred,null,both);
    }
}
