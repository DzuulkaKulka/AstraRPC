using System.Text.Json;
using System.Text.Json.Nodes;

record Settings(bool Project = false, bool Limit = true, bool Both = true, bool Separate = false,
    bool Paused = false, string? Preferred = null);

static class Program
{
    static readonly string Config = Path.Combine(Sessions.Store,"settings.json");
    static readonly string Status = Path.Combine(Sessions.Store,"status.txt");
    static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    static Settings Read() => File.Exists(Config)
        ? JsonSerializer.Deserialize<Settings>(File.ReadAllText(Config)) ?? throw new JsonException()
        : new Settings();

    static void Write(string path, object data)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N");
        File.WriteAllText(temp,JsonSerializer.Serialize(data,Json) + "\n");
        File.Move(temp,path,true);
    }

    static void Set(string key,string value)
    {
        var settings = Read();
        bool Flag() => value switch { "on" => true, "off" => false, _ => throw new ArgumentException("Użyj on lub off") };
        Write(Config,key switch
        {
            "project" => settings with { Project = Flag() },
            "limit" => settings with { Limit = Flag() },
            "both" => settings with { Both = Flag() },
            "separate" => settings with { Separate = Flag() },
            "paused" => settings with { Paused = Flag() },
            "preferred" when value == "auto" || Presence.Ids.ContainsKey(value)
                => settings with { Preferred = value == "auto" ? null : value },
            _ => throw new ArgumentException("Nieznane ustawienie lub aplikacja")
        });
    }

    static void ClaudeHook()
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),".claude","settings.json");
        if (!File.Exists(path)) return;
        var settings = JsonNode.Parse(File.ReadAllText(path))!.AsObject();
        if (settings.ContainsKey("statusLine")) return;
        settings["statusLine"] = new JsonObject { ["type"]="command",
            ["command"]="\"$HOME/.local/bin/astrarpc\" --claude" };
        File.Copy(path,path + ".astrarpc-" + DateTime.UtcNow.Ticks + ".bak");
        Write(path,settings);
        Console.WriteLine("Dodano statusLine Claude Code i zapisano kopię ustawień.");
    }

    static Card[] Cards()
    {
        var s = Read();
        return s.Paused ? [] : Card.Format(Sessions.Detect(s.Preferred,s.Both),s.Project,s.Limit,s.Separate);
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
                message = cards.Length == 0 ? "Brak aktywności" : $"Discord • przyjęto {accepted}/{cards.Length}";
            }
            catch (Exception e)
            {
                foreach (var client in clients.Values) client.Dispose();
                message = "Ponawiam odczyt • " + e.GetType().Name;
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
        if (!OperatingSystem.IsLinux()) return 1;
        Directory.CreateDirectory(Sessions.Store);
        try
        {
            switch (args)
            {
                case ["--claude"]: Sessions.StatusLine(); break;
                case ["--configure-claude"]: ClaudeHook(); break;
                case ["--set",var key,var value]: Set(key,value); break;
                case ["--status"]:
                    Console.WriteLine(JsonSerializer.Serialize(Read(),Json));
                    if (File.Exists(Status)) Console.Write(File.ReadAllText(Status));
                    break;
                case ["--check"]:
                    var cards = Cards();
                    foreach (var card in cards) Console.WriteLine($"{card.Details} | {card.State}");
                    return cards.Length == 0 ? 1 : 0;
                case ["--run"]: await Run(); break;
                default:
                    Console.WriteLine("astrarpc --status | --check | --set project|limit|both|separate|paused on|off | --set preferred auto|Codex|'Claude Code'|Cursor|Antigravity|ChatGPT");
                    return args.Length == 0 || args is ["--help"] ? 0 : 2;
            }
            return 0;
        }
        catch (Exception e) { Console.Error.WriteLine(e.Message); return 1; }
    }
}
