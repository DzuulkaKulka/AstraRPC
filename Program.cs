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
            var p = Sessions.Detect();
            Console.WriteLine(p?.Details(false) + " | " + p?.State());
            return p == null ? 1 : 0;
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
    readonly Discord rpc = new();
    readonly NotifyIcon icon = new();
    readonly ContextMenuStrip menu = new();
    readonly ToolStripMenuItem status = new("Uruchamianie…") {Enabled=false};
    readonly ToolStripMenuItem preview = new() {Enabled=false};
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

    async void Tick()
    {
        if (working) { pending = true; return; }
        working = true;
        try
        {
            var item = paused ? null : await Task.Run(() => Sessions.Detect(preferred));
            if (closing) return;
            if (paused) item = null;
            preview.Text = item == null ? "" : (item.Details(show) + "  |  " + item.State()).Replace("&","&&");
            preview.Visible = item != null;
            await rpc.Update(item,show);
            status.Text = paused ? "Wstrzymano" : item == null ? "Czekam na aplikację" : "Discord • aktywność przyjęta";
        }
        catch (Exception ex)
        {
            rpc.Dispose();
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
        rpc.Dispose();
        icon.Dispose();
        menu.Dispose();
        base.ExitThreadCore();
    }
}

