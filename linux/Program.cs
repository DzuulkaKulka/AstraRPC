using System.Text.Json;
using System.Text.Json.Nodes;

static class Program
{
    static readonly string Status = Path.Combine(Sessions.Store,"status.txt");
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    static void Write(string path, object data)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N");
        File.WriteAllText(temp,JsonSerializer.Serialize(data,Json) + "\n");
        File.Move(temp,path,true);
    }

    static void Set(string key,string value)
    {
        var settings = Settings.Read();
        bool Flag() => value switch { "on" => true, "off" => false, _ => throw new ArgumentException("Use on or off") };
        Settings next = key switch
        {
            "idle" => settings with { Idle = Flag() },
            "project" => settings with { Project = Flag() },
            "limit" => settings with { Limit = Flag() },
            "both" => settings with { Both = Flag() },
            "separate" => settings with { Separate = Flag() },
            "paused" => settings with { Paused = Flag() },
            "preferred" when value == "auto" || Presence.Ids.ContainsKey(value)
                => settings with { Preferred = value == "auto" ? null : value },
            _ => throw new ArgumentException("Unknown setting or app")
        };
        next.Save();
    }

    static void ClaudeHook()
    {
        var path = Path.Combine(Sessions.Home,".claude","settings.json");
        if (!File.Exists(path)) return;
        var settings = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        if (settings.ContainsKey("statusLine")) return;
        settings["statusLine"] = new JsonObject { ["type"]="command",
            ["command"]="\"$HOME/.local/bin/astrarpc\" --claude" };
        File.Copy(path,path + ".astrarpc-" + DateTime.UtcNow.Ticks + ".bak");
        Write(path,settings);
        Console.WriteLine("Added the Claude Code status line and backed up your settings.");
    }

    static Card[] Cards()
    {
        var s = Settings.Read();
        return s.Paused || File.Exists(Settings.Pending) || IdleMonitor.Hidden(s) ? [] : s.Render(s.Detect());
    }

    static async Task Run()
    {
        var clients = new Dictionary<string,Discord>();
        string? last = null;
        while (true)
        {
            string message;
            try
            {
                var cards = Cards();
                foreach (var app in clients.Keys.Except(cards.Select(c => c.App)).ToArray())
                {
                    clients[app].Dispose();
                    clients.Remove(app);
                }
                int accepted = 0;
                foreach (var card in cards)
                {
                    if (!clients.TryGetValue(card.App,out var client)) clients[card.App] = client = new Discord();
                    try { await client.Update(card); accepted++; }
                    catch (Exception e) when (e is IOException or OperationCanceledException or System.Net.Sockets.SocketException or InvalidDataException)
                    { client.Dispose(); }
                }
                message = cards.Length == 0 ? "No activity" : $"Discord • accepted {accepted}/{cards.Length}";
            }
            catch (Exception e)
            {
                foreach (var client in clients.Values) client.Dispose();
                message = "Retrying • " + e.GetType().Name;
            }
            if (message != last)
            {
                Console.WriteLine(message);
                File.WriteAllText(Status,message + "\n");
                last = message;
            }
            await Task.Delay(8000);
        }
    }

    static async Task<int> Main(string[] args)
    {
        if (args is ["--test"]) return Tests.Run();
        if (args is ["--test-editor"]) return await Setup.Run(test:true);
        if (!OperatingSystem.IsLinux() && !OperatingSystem.IsMacOS()) return 1;
        Directory.CreateDirectory(Sessions.Store);
        try
        {
            switch (args)
            {
                case ["--settings"]: return await Setup.Run();
                case ["--prepare-setup"]:
                    if (!File.Exists(Settings.FileName)) File.WriteAllText(Settings.Pending,"");
                    break;
                case ["--setup"]: return await Setup.Run(first:true);
                case ["--claude"]: Sessions.StatusLine(); break;
                case ["--configure-claude"]: ClaudeHook(); break;
                case ["--set",var key,var value]: Set(key,value); break;
                case ["--status"]:
                    Console.WriteLine(JsonSerializer.Serialize(Settings.Read(),Json));
                    if (File.Exists(Status)) Console.Write(File.ReadAllText(Status));
                    break;
                case ["--check"]:
                    var cards = Cards();
                    foreach (var card in cards) Console.WriteLine($"{card.Details} | {card.State}");
                    return cards.Length == 0 ? 1 : 0;
                case ["--run"]: await Run(); break;
                default:
                    Console.WriteLine("astrarpc --settings | --status | --check | --set idle|project|limit|both|separate|paused on|off | --set preferred auto|Codex|'Claude Code'|Cursor|Antigravity|ChatGPT|OpenBot");
                    return args.Length == 0 || args is ["--help"] ? 0 : 2;
            }
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
    }
}
