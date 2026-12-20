using Microsoft.Win32;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        if (args is ["--install",var result])
        {
            ApplicationConfiguration.Initialize();
            using var installer = new Studio(Settings.Read(),true,result);
            return installer.ShowDialog() == DialogResult.OK ? 0 : 2;
        }
        Directory.CreateDirectory(Sessions.Store);
        if (args.Contains("--claude"))
        {
            try { Console.OutputEncoding = System.Text.Encoding.UTF8; Sessions.StatusLine(); return 0; }
            catch { return 1; }
        }
        if (args.Contains("--test")) return Tests.Run();
        if (args.Contains("--check"))
        {
            var settings = Settings.Read() with { Project=false };
            if(args is ["--check","OpenBot"])settings=settings with {Preferred="OpenBot"};
            var items = settings.Detect();
            if(args is ["--check","OpenBot"])items=items.Where(i=>i.App=="OpenBot").ToArray();
            foreach (var card in settings.Render(items))
                Console.WriteLine(card.Details + (card.State == null ? "" : " | " + card.State));
            return items.Length == 0 ? 1 : 0;
        }
        ApplicationConfiguration.Initialize();
        if (args is ["--test-editor"] or ["--render-editor"])
            return Studio.Test(args[0] == "--render-editor");
        bool setup = args.Contains("--setup") || File.Exists(Settings.Pending);
        bool open = setup || args.Contains("--settings");
        using var single = new Mutex(true, @"Local\AstraRPC", out bool first);
        if (!first)
        {
            if (open) File.WriteAllText(Tray.Request,setup ? "setup" : "settings");
            return 0;
        }
        using var tray = new Tray(open,setup);
        Application.Run(tray);
        return 0;
    }
}

sealed class Tray : ApplicationContext
{
    readonly Dictionary<string,Discord> connections = new();
    readonly NotifyIcon icon = new();
    readonly ContextMenuStrip menu = new();
    readonly MenuSummary summary = new();
    readonly System.Windows.Forms.Timer timer = new() {Interval=8000};
    bool working, closing, pending;
    string? lastStatus;

    internal static readonly string Request = Path.Combine(Sessions.Store,"open-studio");
    Studio? studio;
    readonly System.Windows.Forms.Timer requests = new() { Interval=700 };
    void OpenStudio(bool setup)
    {
        if (studio == null || studio.IsDisposed)
        {
            studio = new Studio(Settings.Read(),setup || File.Exists(Settings.Pending));
            studio.FormClosed += (_,_) => { if (!closing) Tick(); };
            studio.Show();
        }
        if (studio.WindowState == FormWindowState.Minimized) studio.WindowState = FormWindowState.Normal;
        studio.Activate();
    }

    public Tray(bool open,bool setup)
    {
        Directory.CreateDirectory(Sessions.Store);
        if (!File.Exists(Settings.FileName)) Settings.Read().Save();
        menu.Items.Add(new ToolStripMenuItem("AstraRPC") {Font = new Font(menu.Font,FontStyle.Bold)});
        summary.AddTo(menu);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Activity studio…",null,(_,_) => OpenStudio(false));
        icon.DoubleClick += (_,_) => OpenStudio(false);
        var priority = new ToolStripMenuItem("Priority override");
        foreach (var name in new[] {"Use saved order"}.Concat(Presence.Ids.Keys))
        {
            var choice = new ToolStripMenuItem(name);
            choice.Click += (_,_) => {
                (Settings.Read() with { Preferred = Presence.Ids.ContainsKey(name) ? name : null }).Save();
                Tick();
            };
            menu.Opening += (_,_) => choice.Checked = (Settings.Read().Preferred ?? "Use saved order") == name;
            priority.DropDownItems.Add(choice);
        }
        menu.Items.Add(priority);
        Option("Show Codex and Claude",s => s.Both,(s,v) => s with {Both=v});
        Option("Separate cards",s => s.Separate,(s,v) => s with {Separate=v});
        Option("Show 5-hour usage",s => s.Limit,(s,v) => s with {Limit=v});
        Option("Show project name",s => s.Project,(s,v) => s with {Project=v});
        Option("Hide when idle",s => s.Idle,(s,v) => s with {Idle=v});
        Option("Pause activity",s => s.Paused,(s,v) => s with {Paused=v});
        Toggle("Start with Windows",Startup.Enabled,Startup.Set);
        var startup=(ToolStripMenuItem)menu.Items[menu.Items.Count-1];
        menu.Opening+=(_,_)=>startup.Checked=Startup.Enabled;
        menu.Items.Add("Quit",null,(_,_) => ExitThread());
        icon.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? SystemIcons.Application;
        icon.ContextMenuStrip = menu;
        icon.Text = "AstraRPC";
        icon.Visible = true;
        timer.Tick += (_,_) => Tick();
        timer.Start();
        requests.Tick += (_,_) => {
            try
            {
                if (!File.Exists(Request)) return;
                var mode = File.ReadAllText(Request);
                File.Delete(Request);
                OpenStudio(mode == "setup");
            }
            catch (IOException) { }
        };
        requests.Start();
        if (open) OpenStudio(setup);
        Tick();
    }

    void Option(string text,Func<Settings,bool> value,Func<Settings,bool,Settings> update)
    {
        Toggle(text,value(Settings.Read()),v => update(Settings.Read(),v).Save());
        var item = (ToolStripMenuItem)menu.Items[menu.Items.Count-1];
        menu.Opening += (_,_) => item.Checked = value(Settings.Read());
    }

    void Toggle(string text,bool initial,Action<bool> apply)
    {
        var item = new ToolStripMenuItem(text) {Checked = initial,CheckOnClick=true};
        item.Click += (_,_) => {
            try { apply(item.Checked); Tick(); }
            catch { item.Checked = !item.Checked; summary.Status.Caption = "Could not save setting"; }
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
            var settings = Settings.Read();
            bool setup = File.Exists(Settings.Pending);
            bool idle = IdleMonitor.Hidden(settings);
            Presence[] items = setup || settings.Paused || idle ? [] : await Task.Run(settings.Detect);
            if (closing || pending) return;
            var cards = settings.Render(items);
            foreach (var app in connections.Keys.Except(cards.Select(i => i.App)).ToArray()) Disconnect(app);
            summary.Update(items,settings.Project,settings.Limit);
            var results = await Task.WhenAll(cards.Select(Publish));
            if (closing) return;
            var count = results.Count(ok => ok);
            summary.Status.Caption = setup ? "Finish setup" : settings.Paused ? "Paused" : idle ? "Hidden while idle" : items.Length == 0 ? "Waiting for an app" :
                count != cards.Length ? $"Discord • accepted {count}/{cards.Length} • retrying" :
                cards.Length < items.Length ? "Discord • shared card" : $"Discord • accepted {count}/{cards.Length}";
        }
        catch (Exception ex)
        {
            foreach (var app in connections.Keys.ToArray()) Disconnect(app);
            summary.Status.Caption = ex is InvalidDataException ? ex.Message : "Reconnecting • " + ex.GetType().Name;
        }
        finally
        {
            working = false;
            if (!closing && lastStatus != summary.Status.Caption)
            {
                lastStatus = summary.Status.Caption;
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
        requests.Dispose();
        studio?.Dispose();
        timer.Dispose();
        foreach (var app in connections.Keys.ToArray()) Disconnect(app);
        icon.Dispose();
        menu.Dispose();
        base.ExitThreadCore();
    }
}

