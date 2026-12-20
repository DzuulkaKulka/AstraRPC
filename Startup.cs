using Microsoft.Win32;

static class Startup
{
    const string Key = @"Software\Microsoft\Windows\CurrentVersion\Run";
    public static bool Enabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(Key);
            return key?.GetValue("AstraRPC") is string;
        }
    }

    public static void Set(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(Key);
        if (enabled) key.SetValue("AstraRPC","\"" + Application.ExecutablePath + "\"");
        else key.DeleteValue("AstraRPC",false);
    }
}
