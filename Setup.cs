using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

static class Setup
{
    static readonly JsonSerializerOptions Json = new();
    public static async Task<int> Run(bool first = false, bool test = false)
    {
        if (first && !File.Exists(Settings.FileName)) File.WriteAllText(Settings.Pending,"");
        first |= File.Exists(Settings.Pending);
        using var lifetime = new CancellationTokenSource(TimeSpan.FromMinutes(30));
        var key = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { ContentRootPath=AppContext.BaseDirectory });
        builder.Logging.ClearProviders();
        builder.WebHost.ConfigureKestrel(k => {
            k.Listen(IPAddress.Loopback,0);
            k.Limits.MaxRequestBodySize = 32768;
        });
        await using var server = builder.Build();
        using var reader = new StreamReader(Assembly.GetExecutingAssembly().GetManifestResourceStream("Setup.html")!);
        var html = reader.ReadToEnd();
        var original = test ? new Settings() : Settings.Read();
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        string origin = "";
        server.Use(async (context,next) => {
            var req = context.Request;
            context.Response.Headers["Cache-Control"] = "no-store";
            context.Response.Headers["Content-Security-Policy"] = "default-src 'none'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; connect-src 'self'; img-src data:; frame-ancestors 'none'; base-uri 'none'; form-action 'none'";
            context.Response.Headers["Referrer-Policy"] = "no-referrer";
            if ("http://" + req.Host.Value != origin || (req.Path != "/" &&
                (req.Headers["X-Astra-Key"] != key || (req.Headers.ContainsKey("Origin") && req.Headers.Origin != origin))))
            {
                context.Response.StatusCode = 403;
                return;
            }
            try { await next(); }
            catch (JsonException) { context.Response.StatusCode = 400; }
        });
        server.MapGet("/",() => Results.Content(html,"text/html",Encoding.UTF8));
        server.MapGet("/config",() => Results.Json(new {
            settings = original, apps = Settings.Apps, first, idleAvailable = IdleMonitor.Seconds() != null
        },Json));
        server.MapPost("/preview/{app}", async (string app,HttpContext ctx) => {
            var settings = Settings.Parse(await new StreamReader(ctx.Request.Body).ReadToEndAsync());
            if (!Settings.Apps.Contains(app) && app != "Combined") return Results.BadRequest();
            var reset = DateTimeOffset.UtcNow.ToUnixTimeSeconds()+5041;
            var codex = new Presence("Codex",default,"Orbit","gpt-6.3-astra",42,reset);
            var claude = new Presence("Claude Code",default,"Nova","claude-sonnet-5-5",27,reset);
            Presence[] sample = app switch {
                "OpenBot"=>[new(app,default,Model:"gpt-6.3-astra"){OtherModels=["claude-sonnet-5-5"]}],
                "Combined" => [codex,claude], "Codex" => [codex], "Claude Code" => [claude],
                "ChatGPT" => [new(app,default)], _ => [new(app,default,"Orbit")]
            };
            var card = (settings with {Separate=false}).Render(sample).Single();
            return Results.Json(new {card.App,card.Details,card.State},Json);
        });
        server.MapPost("/save",async (HttpContext ctx) => {
            var updated = Settings.Parse(await new StreamReader(ctx.Request.Body).ReadToEndAsync());
            if (!test)
            {
                if (JsonSerializer.Serialize(Settings.Read()) != JsonSerializer.Serialize(original)) return Results.Conflict();
                updated.Save();
                File.Delete(Settings.Pending);
            }
            ctx.Response.OnCompleted(() => { done.TrySetResult(); return Task.CompletedTask; });
            return Results.Ok();
        });
        await server.StartAsync();
        origin = server.Urls.Single();
        var url = origin + "/#" + key;
        if (test)
        {
            using var client = new HttpClient { BaseAddress = new Uri(origin) };
            if ((await client.GetAsync("/config")).StatusCode != HttpStatusCode.Forbidden) return 1;
            client.DefaultRequestHeaders.Add("X-Astra-Key",key);
            if (!(await client.GetStringAsync("/config")).Contains("Codex")) return 2;
            if (!(await client.GetStringAsync("/")).Contains("AstraRPC")) return 3;
            var preview = await client.PostAsync("/preview/Codex",new StringContent("{}"));
            if (!(await preview.Content.ReadAsStringAsync()).Contains("42%")) return 4;
            if (!(await client.PostAsync("/save",new StringContent("{}"))).IsSuccessStatusCode) return 5;
        }
        else
        {
            if (OperatingSystem.IsWindows()) Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
            else
            {
                Console.WriteLine("Open the local editor in your browser: " + url);
                var opener = OperatingSystem.IsMacOS() ? "/usr/bin/open" : "/usr/bin/xdg-open";
                if (File.Exists(opener)) Process.Start(new ProcessStartInfo(opener){ArgumentList={url}});
            }
        }
        try { await done.Task.WaitAsync(lifetime.Token); }
        catch (OperationCanceledException) { return 1; }
        finally { await server.StopAsync(); }
        return 0;
    }
}
