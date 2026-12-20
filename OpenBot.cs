using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

static class OpenBot
{
    const string Library = "astrarpc-sqlite";
    static OpenBot()
    {
        NativeLibrary.SetDllImportResolver(typeof(OpenBot).Assembly, (name,assembly,paths) =>
        {
            if (name != Library) return IntPtr.Zero;
            string lib = OperatingSystem.IsWindows() ? Path.Combine(Environment.SystemDirectory,"winsqlite3.dll")
                : OperatingSystem.IsMacOS() ? "/usr/lib/libsqlite3.dylib" : "libsqlite3.so.0";
            return NativeLibrary.Load(lib);
        });
    }

    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]
    static extern int sqlite3_open_v2([MarshalAs(UnmanagedType.LPUTF8Str)] string path,out IntPtr db,int flags,IntPtr vfs);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]
    static extern int sqlite3_prepare_v2(IntPtr db,[MarshalAs(UnmanagedType.LPUTF8Str)] string sql,int length,out IntPtr stmt,IntPtr tail);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]
    static extern int sqlite3_step(IntPtr stmt);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]
    static extern IntPtr sqlite3_column_text(IntPtr stmt,int column);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]
    static extern int sqlite3_finalize(IntPtr stmt);
    [DllImport(Library,CallingConvention=CallingConvention.Cdecl)]
    static extern int sqlite3_close(IntPtr db);

    internal static string Database => Path.Combine(OperatingSystem.IsMacOS()
        ? Path.Combine(Sessions.Home,"Library","Application Support")
        : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"OpenBot","openbot.db");

    // Only the latest event per agent counts. Avoid carrying an old model across restarts.
    internal static Presence Detect(DateTime started,string? path=null)
    {
        var fallback=new Presence("OpenBot",started);
        path??=Database;
        if (!File.Exists(path)) return fallback;
        var cutoff=new DateTimeOffset(new[]{started,DateTime.UtcNow.AddMinutes(-15)}.Max()).ToUnixTimeSeconds();
        IntPtr db=IntPtr.Zero;
        try
        {
            if (sqlite3_open_v2(path,out db,1,IntPtr.Zero)!=0) return fallback; // SQLITE_OPEN_READONLY
            var events=new List<(string agent,string model,long time)>();
            foreach(var table in new[]{"agent_usage_activity","agent_usage_records"})
            {
                var sql=$"""
                    SELECT agent_id, model, strftime('%s',occurred_at) FROM
                    (SELECT agent_id, model, occurred_at FROM {table} ORDER BY occurred_at DESC LIMIT 100)
                    WHERE length(model) BETWEEN 2 AND 128 AND length(agent_id) BETWEEN 1 AND 256
                    """;
                if(sqlite3_prepare_v2(db,sql,-1,out var stmt,IntPtr.Zero)!=0)continue;
                try
                {
                    string Field(int n)=>Marshal.PtrToStringUTF8(sqlite3_column_text(stmt,n))??"";
                    while(sqlite3_step(stmt)==100)
                        if(long.TryParse(Field(2),out var time) && time>=cutoff && time<=DateTimeOffset.UtcNow.ToUnixTimeSeconds()+5)
                            events.Add((Field(0),Field(1),time));
                }
                finally {sqlite3_finalize(stmt);}
            }
            var recent=events.OrderByDescending(e=>e.time).DistinctBy(e=>e.agent).ToArray();
            var names=recent.Select(e=>SafeModel(e.model)).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).Take(3).ToArray();
            return names.Length==0 ? fallback : fallback with {
                Seen=DateTimeOffset.FromUnixTimeSeconds(recent[0].time).UtcDateTime,
                Model=names[0],OtherModels=names.Skip(1).ToArray()
            };
        }
        catch(Exception ex) when(ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        { return fallback; }
        finally { if(db!=IntPtr.Zero)sqlite3_close(db); }
    }

    internal static string? SafeModel(string raw)
    {
        var name=raw.Split('/').Last().Trim();
        return Regex.IsMatch(name,@"\A(?:gpt|o[134]|claude|gemini|grok|llama|deepseek|qwen|mistral|codestral|kimi|glm|minimax|nova|gemma|command|sonar|phi|opus|sonnet|haiku)[a-z0-9._ +()-]{0,60}\z",RegexOptions.IgnoreCase|RegexOptions.CultureInvariant)
            ? name : null;
    }
}
