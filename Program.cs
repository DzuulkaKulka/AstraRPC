using Microsoft.Win32;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Contains("--claude"))
        {
            try { Console.OutputEncoding = System.Text.Encoding.UTF8; Sessions.StatusLine(); return 0; }
            catch { return 1; }
        }
        if (args.Contains("--test")) return Tests.Run();
        if (args.Contains("--check"))
        {
            var items = Sessions.Detect(null,File.Exists(Tray.BothFlag));
            foreach (var card in Card.Format(items,false,!File.Exists(Tray.HideLimit),File.Exists(Tray.Separate)))
                Console.WriteLine(card.Details + (card.State == null ? "" : " | " + card.State));
            return items.Length == 0 ? 1 : 0;
        }
        using var single = new Mutex(true, @"Local\AstraRPC", out bool first);
        if (!first) return 0;
        ApplicationConfiguration.Initialize();
        using var tray = new Tray();
        Application.Run(tray);
        return 0;
    }
}

sealed class Tray : ApplicationContext
{
    public static readonly string BothFlag = Path.Combine(Sessions.Store,"show-both");
    public static readonly string HideLimit = Path.Combine(Sessions.Store,"hide-limit");
    public static readonly string Separate = Path.Combine(Sessions.Store,"separate-cards");
    bool limit = !File.Exists(HideLimit), separate = File.Exists(Separate);
    readonly Dictionary<string,Discord> connections = new();
    bool both = File.Exists(BothFlag);
    readonly NotifyIcon icon = new();
    readonly ContextMenuStrip menu = new();
    readonly ToolStripMenuItem status = new("Uruchamianie…") {Enabled=false};
    readonly ToolStripMenuItem preview = new() {Enabled=false};
    readonly ToolStripMenuItem missing = new() {Enabled=false, Visible=false};
    readonly System.Windows.Forms.Timer timer = new() {Interval=8000};
    readonly string flag = Path.Combine(Sessions.Store,"show-project");
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    bool paused, show, working, closing, pending;
    string? preferred;
    string? lastStatus;

    public Tray()
    {
        Directory.CreateDirectory(Sessions.Store);
        show = File.Exists(flag);
        menu.Items.Add(new ToolStripMenuItem("AstraRPC") {Font = new Font(menu.Font,FontStyle.Bold)});
        menu.Items.Add(status);
        menu.Items.Add(preview);
        menu.Items.Add(missing);
        menu.Items.Add(new ToolStripSeparator());
        var priority = new ToolStripMenuItem("Pierwszeństwo");
        foreach (var name in new[] {"Automatycznie"}.Concat(Presence.Ids.Keys))
        {
            var choice = new ToolStripMenuItem(name) {Checked = name == "Automatycznie"};
            choice.Click += (_,_) => {
                preferred = Presence.Ids.ContainsKey(name) ? name : null;
                foreach (ToolStripMenuItem option in priority.DropDownItems) option.Checked = option == choice;
                Tick();
            };
            priority.DropDownItems.Add(choice);
        }
        menu.Items.Add(priority);
        Toggle("Pokaż oba • Codex i Claude Code",both,v => {
            if (v) File.WriteAllText(BothFlag,""); else File.Delete(BothFlag);
            both = v;
        });
        Toggle("Osobne karty zamiast wspólnej",separate,v => {
            if (v) File.WriteAllText(Separate,""); else File.Delete(Separate);
            separate = v;
        });
        Toggle("Pokaż zużycie limitu 5h",limit,v => {
            if (v) File.Delete(HideLimit); else File.WriteAllText(HideLimit,"");
            limit = v;
        });
        Toggle("Pokaż nazwę projektu",show,v => {
            if (v) File.WriteAllText(flag,""); else File.Delete(flag);
            show = v;
        });
        Toggle("Wstrzymaj aktywność",false,v => paused = v);
        using var run = Registry.CurrentUser.OpenSubKey(RunKey);
        Toggle("Uruchamiaj z Windows",run?.GetValue("AstraRPC") != null,v => {
            using var key = Registry.CurrentUser.CreateSubKey(RunKey);
            if (v) key.SetValue("AstraRPC", "\"" + Application.ExecutablePath + "\"");
            else key.DeleteValue("AstraRPC",false);
        });
        menu.Items.Add("Zakończ",null,(_,_) => ExitThread());
        icon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        icon.ContextMenuStrip = menu;
        icon.Text = "AstraRPC";
        icon.Visible = true;
        timer.Tick += (_,_) => Tick();
        timer.Start();
        Tick();
    }

    void Toggle(string text,bool initial,Action<bool> apply)
    {
        var item = new ToolStripMenuItem(text) {Checked = initial,CheckOnClick=true};
        item.Click += (_,_) => {
            try { apply(item.Checked); Tick(); }
            catch { item.Checked = !item.Checked; status.Text = "Nie udało się zapisać ustawienia"; }
        };
        menu.Items.Add(item);
    }

    void Disconnect(string app)
    {
        if (connections.Remove(app, out var rpc)) rpc.Dispose();
    }

    async Task<bool> Publish(Card item)
    {
        if (!connections.TryGetValue(item.App, out var rpc))
            connections[item.App] = rpc = new Discord();
        try { await rpc.Update(item); return true; }
        catch { Disconnect(item.App); return false; }
    }

    async void Tick()
    {
        if (working) { pending = true; return; }
        working = true;
        try
        {
            Presence[] items = paused ? [] : await Task.Run(() => Sessions.Detect(preferred,both));
            if (closing) return;
            if (paused) items = [];
            var cards = Card.Format(items,show,limit,separate);
            foreach (var app in connections.Keys.Except(cards.Select(i => i.App)).ToArray()) Disconnect(app);
            preview.Text = string.Join(Environment.NewLine,cards.Select(i => i.Details + (i.State == null ? "" : Environment.NewLine + i.State))).Replace("&","&&");
            preview.Visible = items.Length > 0;
            var unavailable = items.Where(i => (i.App is "Codex" or "Claude Code") && !i.HasLimit).Select(i => i.App).ToArray();
            missing.Text = "Brak danych o limicie 5h • " + string.Join(", ",unavailable);
            missing.Visible = limit && unavailable.Length > 0;
            var results = await Task.WhenAll(cards.Select(Publish));
            if (closing) return;
            var count = results.Count(ok => ok);
            status.Text = paused ? "Wstrzymano" : items.Length == 0 ? "Czekam na aplikację" :
                count != cards.Length ? $"Discord • przyjęto {count}/{cards.Length} • ponawiam" :
                cards.Length < items.Length ? "Discord • przyjęto wspólną kartę" : $"Discord • przyjęto {count}/{cards.Length}";
        }
        catch (Exception ex)
        {
            foreach (var app in connections.Keys.ToArray()) Disconnect(app);
            status.Text = ex is InvalidDataException ? ex.Message : "Ponawiam połączenie • " + ex.GetType().Name;
        }
        finally
        {
            working = false;
            if (!closing && lastStatus != status.Text)
            {
                lastStatus = status.Text;
                var tip = "AstraRPC • " + lastStatus;
                icon.Text = tip[..Math.Min(63,tip.Length)];
                try { File.WriteAllText(Path.Combine(Sessions.Store,"status.txt"),lastStatus); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) {}
            }
            if (!closing && pending) { pending = false; Tick(); }
        }
    }

    protected override void ExitThreadCore()
    {
        closing = true;
        timer.Dispose();
        foreach (var app in connections.Keys.ToArray()) Disconnect(app);
        icon.Dispose();
        menu.Dispose();
        base.ExitThreadCore();
    }
}

