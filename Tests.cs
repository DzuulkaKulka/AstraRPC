static class Tests
{
    public static int Run()
    {
        var path = Path.GetTempFileName();
        try
        {
            File.WriteAllLines(path, [
                """{"payload":{"source":"vscode","cwd":"C:\\Private\\Demo"}}""",
                """{"type":"turn_context","payload":{"model":"gpt-test"}}""",
                """{"type":"event_msg","payload":{"type":"token_count","rate_limits":{"primary":{"window_minutes":300,"used_percent":42,"resets_at":4102444800}}}}""",
                """{"type":"event_msg","payload":{"type":"token_count","rate_limits":{"primary":{"window_minutes":10080,"used_percent":90}}}}""",
                """{"type":"turn_context","payload":{"model":"""
            ]);
            var item = Sessions.ReadLog(new(path),true)!;
            if (item.Details(false) != "Codex" || item.Details(true) != "Codex • Demo"
                || !item.State().Contains("42%") || (item with {Reset=1}).State() != "gpt-test") return 1;
            File.WriteAllText(path, """{"type":"assistant","message":{"model":"claude-sonnet","content":"private"}}""");
            File.SetLastWriteTimeUtc(path,DateTime.UtcNow.AddSeconds(-10));
            if (Sessions.ReadLog(new(path),false)?.State() != "claude-sonnet") return 2;
            if (new Presence("Cursor",default,null,"C:\\private").State() != "AstraRPC") return 3;
            Console.WriteLine("OK");
            return 0;
        }
        finally { File.Delete(path); }
    }
}
