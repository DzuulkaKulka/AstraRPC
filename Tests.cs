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
            var unchanged = File.GetLastWriteTimeUtc(path);
            File.AppendAllText(path, """
                {"timestamp":"2098-01-01T10:00:00Z","type":"event_msg","payload":{"type":"token_count","rate_limits":{"primary":{"window_minutes":300,"used_percent":74,"resets_at":4102444800}}}}
                """);
            File.SetLastWriteTimeUtc(path,unchanged);
            var updated = Sessions.ReadLog(new(path),true)!;
            if (updated.Used != 74 || updated.LimitTime.Year != 2098) return 20;
            var active = item with {Account="a",Used=63};
            var helper = updated with {Account="a",Model=null,Project="Other"};
            var foreign = helper with {Account="b",Used=98,LimitTime=helper.LimitTime.AddMinutes(1)};
            var latest = Sessions.LatestCodex([active,helper,foreign]);
            if (latest?.Used != 74 || latest.Model != item.Model || latest.Project != "Demo") return 21;
            if (Sessions.LatestCodex([active,helper with {Reset=1}])?.Used != 63) return 22;
            if (Sessions.LatestCodex([active,helper with {Used=2}])?.Used != 2) return 23;
            File.WriteAllText(path, """{"type":"assistant","message":{"model":"claude-sonnet","content":"private"}}""");
            File.SetLastWriteTimeUtc(path,DateTime.UtcNow.AddSeconds(-10));
            if (Sessions.ReadLog(new(path),false)?.State() != "claude-sonnet") return 2;
            if (new Presence("Cursor",default,null,"C:\\private").State() != "") return 3;
            var claude = new Presence("Claude Code",DateTime.UtcNow);
            var chat = new Presence("ChatGPT",DateTime.UtcNow);
            Presence[] apps = [chat, item, claude with {Seen = default}, claude];
            if (!Sessions.SelectActivities(apps,null,"Codex",true).SequenceEqual([item,claude])) return 4;
            if (!Sessions.SelectActivities(apps,null,"Claude Code",false).SequenceEqual([claude])) return 5;
            if (!Sessions.SelectActivities([item,chat],null,null,true).SequenceEqual([item])) return 6;
            if (!Sessions.SelectActivities(apps,"ChatGPT",null,true).SequenceEqual([chat])) return 7;
            if (Sessions.SelectActivities([],null,null,true).Length != 0) return 8;
            var second = claude with {Project="Hidden", Model="Sonnet", Used=12, Reset=item.Reset};
            foreach (bool separate in new[]{true,false})
            foreach (bool project in new[]{true,false})
            foreach (bool limit in new[]{true,false})
            {
                var cards = Card.Format([second,item],project,limit,separate);
                var text = System.Text.Json.JsonSerializer.Serialize(cards);
                if (cards.Length != (separate ? 2 : 1) || !text.Contains("Sonnet") || !text.Contains("gpt-test")) return 9;
                if (text.Contains("Demo") != project || text.Contains("Hidden") != project) return 10;
                if (text.Contains("42%") != limit || text.Contains("12%") != limit) return 11;
            }
            if (Card.Format([new("Codex",default,"AstraRPC")],false,true,false).Single().Details != "Active") return 12;
            var astra = item with {Model="gpt-6.3-astra", Used=63};
            var single = Card.Format([astra],false,true,false).Single();
            if (single.Details != "GPT 6.3 Astra" || single.State != "63% of 5h limit used") return 13;
            if (Card.Format([astra],false,false,false).Single().State != null) return 14;
            var combined = Card.Format([astra,claude with {Model="claude-sonnet-5-5"}],false,true,false).Single();
            if (combined.Details != "GPT 6.3 Astra · 63% of 5h limit used" || combined.State != "Claude Sonnet 5.5") return 15;
            var custom = new Settings(Templates:new() { ["Codex"]=new("{model} · {project}","{limit} used · {remaining} left") });
            var sample = custom.Render([astra]).Single();
            if (sample.Details!="GPT 6.3 Astra" || sample.State!="63% used · 37% left") return 24;
            var hidden = (custom with {Limit=false}).Render([astra]).Single();
            if (hidden.State!.Contains('%') || hidden.Details.Contains("Demo")) return 25;
            if ((custom with {Project=true}).Render([astra]).Single().Details!="GPT 6.3 Astra · Demo") return 26;
            if (IdleMonitor.Hide(custom,800) || IdleMonitor.Hide(custom with {Idle=true},599)
                || !IdleMonitor.Hide(custom with {Idle=true},600)) return 27;
            if (Sessions.SelectActivities(apps,null,"Codex",true,["ChatGPT","Claude Code","Codex"]).Single()!=chat) return 28;
            if (Settings.Parse(System.Text.Json.JsonSerializer.Serialize(custom)).Render([astra]).Single()!=sample) return 29;
            var pair = new Settings(Templates:new() { ["Combined"]=new("{codex.model}","{claude.model} · {claude.limit}") });
            if (pair.Render([astra,second]).Single().State!="Sonnet · 12%") return 30;
            var old=Settings.Parse("""{"Order":["Cursor","Codex","Claude Code","ChatGPT","Antigravity"]}""");
            if(old.Order?.First()!="Cursor" || old.Order.Last()!="OpenBot")return 31;
            var bot=OpenBot.Detect(DateTime.UtcNow,path);
            if(bot.Model!=null || old.Render([bot]).Single().Details!="OpenBot")return 32;
            if(OpenBot.SafeModel("sk-secret")!=null || OpenBot.SafeModel("openai/gpt-4.1")!="gpt-4.1")return 33;
            bot=bot with {Model="gpt-6.3-astra",OtherModels=["claude-sonnet-5-5"]};
            if(old.Render([bot]).Single().State!="GPT 6.3 Astra · Claude Sonnet 5.5")return 34;
            if(Sessions.SelectActivities([bot,astra],null,"OpenBot",true).Single()!=bot)return 35;
            if(Sessions.SelectActivities([bot,astra],null,"OpenBot",true,old.Order).Single()!=astra)return 36;
#if WINDOWS
            using var menu = new ContextMenuStrip();
            var summary = new MenuSummary();
            summary.AddTo(menu);
            menu.Items.Add("Show Codex and Claude");
            menu.PerformLayout();
            var size = menu.GetPreferredSize(Size.Empty);
            var heights = menu.Items.Cast<ToolStripItem>().Select(row => row.Height).ToArray();
            var longProject = second with { Project = new string('W',100), Model="claude-sonnet-5-5" };
            foreach (var selection in new Presence[][] { [astra], [longProject], [astra,longProject], [longProject,astra], [] })
            foreach (var limit in new[]{true,false})
            foreach (var showProject in new[]{true,false})
            {
                summary.Status.Caption = selection.Length == 2 ? "Discord • shared card" : "Discord • accepted 1/1";
                summary.Update(selection,showProject,limit);
                menu.PerformLayout();
                if (menu.GetPreferredSize(Size.Empty) != size) return 16;
                if (!menu.Items.Cast<ToolStripItem>().Select(row => row.Height).SequenceEqual(heights)) return 17;
                var captions = string.Join(" ",menu.Items.OfType<SummaryRow>().Select(row => row.Caption));
                if (!showProject && (captions.Contains("Demo") || captions.Contains("WWW"))) return 18;
                if (!limit && captions.Contains('%')) return 19;
            }
            Console.WriteLine($"Menu test: {size}, row: {menu.Items[0].Height}");
#endif
            Console.WriteLine("OK");
            return 0;
        }
        finally { File.Delete(path); }
    }
}
