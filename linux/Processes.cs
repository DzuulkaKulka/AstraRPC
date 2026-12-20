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

    [System.Runtime.InteropServices.DllImport("libc")]
    static extern uint geteuid();

    static Dictionary<int,string> MacProcesses()
    {
        // Request executable names only. Arguments may contain prompts.
        using var ps = Process.Start(new ProcessStartInfo("/bin/ps")
        {
            ArgumentList = { "-U", geteuid().ToString(), "-o", "pid=,comm=" },
            UseShellExecute = false, RedirectStandardOutput = true
        }) ?? throw new IOException("Could not start ps");
        var result = new Dictionary<int,string>();
        while (ps.StandardOutput.ReadLine() is {} line)
        {
            var parts = line.Trim().Split(' ',2,StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 2 || !int.TryParse(parts[0],out var pid)) continue;
            var name = Path.GetFileName(parts[1]);
            if (name == "Claude" && parts[1].Contains("Claude.app/Contents/MacOS/")) continue;
            result[pid] = name.ToLowerInvariant();
        }
        ps.WaitForExit();
        if (ps.ExitCode != 0) throw new IOException("Could not list processes");
        return result;
    }

    static Presence[] DetectUnix(string? preferred, bool both, string[]? order)
    {
        var mac = OperatingSystem.IsMacOS() ? MacProcesses() : null;
        var uid = mac == null ? Uid(Environment.ProcessId) ?? throw new IOException("Missing user ID") : null;
        var apps = new List<Presence>();
        var claude = new HashSet<int>();
        var codex = new List<DateTime>();
        DateTime? openBot=null;
        foreach (var process in Process.GetProcesses())
        using (process)
        {
            try
            {
                if (mac == null && Uid(process.Id) != uid) continue;
                var name = mac == null ? AppName(process) : mac.GetValueOrDefault(process.Id);
                if (name == "codex") codex.Add(process.StartTime.ToUniversalTime());
                else if (name == "claude") claude.Add(process.Id);
                else if (name=="openbot")
                {
                    var started=process.StartTime.ToUniversalTime();
                    if(openBot==null || started<openBot)openBot=started;
                }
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
        if (openBot.HasValue) apps.Add(OpenBot.Detect(openBot.Value));
        if (claude.Count > 0)
        {
            var sessions = ClaudeSessions(claude).ToArray();
            if (sessions.Length == 0) apps.Add(new("Claude Code",DateTime.UnixEpoch));
            else apps.AddRange(sessions);
        }
        return SelectActivities(apps,preferred,null,both,order);
    }
}
