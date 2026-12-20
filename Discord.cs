using System.IO.Pipes;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;

sealed class Discord : IDisposable
{
    Stream? pipe;
    string? current;
    int currentPid;
    object? previous;
    DateTime refresh;
    long start;
    public void Dispose()
    {
        pipe?.Dispose();
        pipe = null;
        current = null;
        previous = null;
    }

    async Task Send(int op, byte[] payload, CancellationToken token)
    {
        var frame = new byte[8 + payload.Length];
        BitConverter.TryWriteBytes(frame.AsSpan(), op);
        BitConverter.TryWriteBytes(frame.AsSpan(4), payload.Length);
        payload.CopyTo(frame, 8);
        await pipe!.WriteAsync(frame, token);
    }

    async Task Exchange(int op, object data, string? nonce)
    {
        using var timeout = new CancellationTokenSource(4000);
        var token = timeout.Token;
        await Send(op, JsonSerializer.SerializeToUtf8Bytes(data, JsonOptions), token);
        var header = new byte[8];
        while (true)
        {
            await pipe!.ReadExactlyAsync(header, token);
            int kind = BitConverter.ToInt32(header);
            int size = BitConverter.ToInt32(header, 4);
            if (size is < 0 or > 1048576) throw new InvalidDataException();
            var payload = new byte[size];
            await pipe.ReadExactlyAsync(payload, token);
            if (kind == 3) { await Send(4, payload, token); continue; }
            if (kind == 4) continue;
            var reply = JsonNode.Parse(payload);
            string? evt = reply?["evt"]?.ToString();
            if (kind != 1 || evt == "ERROR")
                throw new InvalidDataException("Discord RPC error " + (reply?["data"]?["code"] ?? reply?["code"]));
            if (nonce == null ? evt == "READY" : reply?["nonce"]?.ToString() == nonce) return;
        }
    }

    static readonly JsonSerializerOptions JsonOptions = new()
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };

    public async Task Update(Card item)
    {
        if (current != item.App || currentPid != item.ProcessId)
        {
            Dispose();
            if (!OperatingSystem.IsWindows()) pipe = await ConnectUnix();
            else for (int i = 0; i < 10; i++)
            {
                var client = new NamedPipeClientStream(".", "discord-ipc-" + i, PipeDirection.InOut, PipeOptions.Asynchronous,
                    System.Security.Principal.TokenImpersonationLevel.Identification);
                pipe = client;
                try { await client.ConnectAsync(100); break; }
                catch (TimeoutException) { Dispose(); }
            }
            if (pipe == null) throw new IOException();
            await Exchange(0, new { v = 1, client_id = Presence.Ids[item.App] }, null);
            start = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            current = item.App;
            currentPid = item.ProcessId;
        }
        var activity = new { details = item.Details, state = item.State, timestamps = new { start },
            status_display_type = item.App=="OpenBot" ? (int?)2 : null };
        if (activity.Equals(previous) && DateTime.UtcNow < refresh) return;
        var nonce = Guid.NewGuid().ToString();
        await Exchange(1, new { cmd = "SET_ACTIVITY", args = new { pid = currentPid, activity }, nonce }, nonce);
        previous = activity;
        refresh = DateTime.UtcNow.AddSeconds(24);
    }

    static IEnumerable<string> SocketDirectories()
    {
        var root = Environment.GetEnvironmentVariable("XDG_RUNTIME_DIR");
        if (OperatingSystem.IsMacOS())
        {
            if (!string.IsNullOrEmpty(root)) yield return root;
            yield return Path.GetTempPath();
        }
        else if (!string.IsNullOrEmpty(root))
        {
            yield return root;
            yield return Path.Combine(root,"app/com.discordapp.Discord");
            yield return Path.Combine(root,"snap.discord");
        }
    }

    static async Task<Stream> ConnectUnix()
    {
        using var timeout = new CancellationTokenSource(2500);
        foreach (var dir in SocketDirectories())
        for (int i=0; i<10; i++)
        {
            var path = Path.Combine(dir,$"discord-ipc-{i}");
            if (!File.Exists(path)) continue;
            var socket = new Socket(AddressFamily.Unix,SocketType.Stream,ProtocolType.Unspecified);
            try
            {
                await socket.ConnectAsync(new UnixDomainSocketEndPoint(path),timeout.Token);
                return new NetworkStream(socket,ownsSocket:true);
            }
            catch (SocketException) { socket.Dispose(); }
            catch { socket.Dispose(); throw; }
        }
        throw new IOException("Discord IPC socket not found");
    }
}
