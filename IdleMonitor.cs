using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

static class IdleMonitor
{
    [StructLayout(LayoutKind.Sequential)]
    struct LastInput { public uint Size, Tick; }
    [DllImport("user32.dll")] static extern bool GetLastInputInfo(ref LastInput input);
    [DllImport("/System/Library/Frameworks/CoreGraphics.framework/CoreGraphics")]
    static extern double CGEventSourceSecondsSinceLastEventType(int source, uint eventType);

    static string? Query(string path,string args)
    {
        if (!File.Exists(path)) return null;
        using var p = Process.Start(new ProcessStartInfo(path,args) {
            UseShellExecute=false, RedirectStandardOutput=true, RedirectStandardError=true
        });
        if (p == null) return null;
        if (!p.WaitForExit(1200)) { p.Kill(); return null; }
        return p.ExitCode == 0 ? p.StandardOutput.ReadToEnd().Trim() : null;
    }

    internal static double? Seconds()
    {
        try
        {
            if (OperatingSystem.IsWindows())
            {
                var info = new LastInput { Size = 8 };
                return GetLastInputInfo(ref info) ? unchecked((uint)Environment.TickCount-info.Tick)/1000d : null;
            }
            if (OperatingSystem.IsMacOS()) return CGEventSourceSecondsSinceLastEventType(0,uint.MaxValue);
            var result = Query("/usr/bin/gdbus","call --session --dest org.gnome.Mutter.IdleMonitor --object-path /org/gnome/Mutter/IdleMonitor/Core --method org.gnome.Mutter.IdleMonitor.GetIdletime");
            if (result != null && long.TryParse(Regex.Match(result,@"uint64 (\d+)").Groups[1].Value,out var ms))
                return ms/1000d;
            if (long.TryParse(Query("/usr/bin/xprintidle",""),out var x)) return x/1000d;
        }
        catch (Exception e) when (e is System.ComponentModel.Win32Exception or InvalidOperationException or DllNotFoundException or EntryPointNotFoundException) {}
        return null;
    }

    internal static bool Hide(Settings settings, double? seconds) => settings.Idle && seconds >= settings.Minutes * 60;
    public static bool Hidden(Settings settings) => settings.Idle && Hide(settings,Seconds());
}
