using System.Drawing.Drawing2D;
using System.Text.Json;

sealed partial class Studio : Form
{
    static readonly Color Bg = Color.FromArgb(16,16,24), Surface = Color.FromArgb(28,28,40),
        Soft = Color.FromArgb(43,42,59), Light = Color.FromArgb(244,242,255),
        Muted = Color.FromArgb(178,177,197), Accent = Color.FromArgb(192,172,255),
        Green = Color.FromArgb(124,227,189);
    readonly Settings initial;
    readonly string[] order;
    readonly Dictionary<string,Template> templates;
    readonly bool wizard;
    readonly string? installResult;
    readonly AppMark[] marks=new AppMark[Settings.Apps.Length];
    readonly ToggleSwitch startup=new();
    readonly bool originalStartup;
    readonly Panel[] pages = new Panel[3];
    readonly Button[] tabs = new Button[3];
    readonly Label[] names = new Label[Settings.Apps.Length];
    readonly ToggleSwitch custom = new(), both = new(), separate = new(), project = new(),
        limit = new(), idle = new(), pause = new();
    readonly TextBox minutes = new() { MaxLength=3, BorderStyle=BorderStyle.None, TextAlign=HorizontalAlignment.Center };
    readonly Picker card = new(), source = new();
    readonly TextBox details = new(), state = new();
    readonly Button[] chips = new Button[7];
    readonly Label warning;
    readonly Panel preview;
    readonly Button back, save;
    TextBox field;
    bool loading, ready, reordered;
    int page;
    string Key => card.SelectedIndex == Settings.Apps.Length ? "Combined" : Settings.Apps[card.SelectedIndex];

    static T At<T>(Control parent, T c, int x,int y,int w,int h) where T:Control
    {
        c.SetBounds(x,y,w,h);
        parent.Controls.Add(c);
        return c;
    }
    static Font Face(float size,bool bold=false) => new("Segoe UI",size,bold ? FontStyle.Bold : FontStyle.Regular);
    static Label Caption(Control parent,string text,int x,int y,int w,int h,float size=10,bool bold=false,Color? color=null)
        => At(parent,new Label { Text=text, ForeColor=color??Light, Font=Face(size,bold), UseMnemonic=false,
            TextAlign=ContentAlignment.MiddleLeft, AutoEllipsis=true },x,y,w,h);
    static Button ActionButton(Control parent,string title,int x,int y,int w,int h,Action action)
    {
        var b = At(parent,new Pill { Text=title,FlatStyle=FlatStyle.Flat,BackColor=Soft,ForeColor=Light,
            Cursor=Cursors.Hand,Font=Face(9,true),UseVisualStyleBackColor=false,UseMnemonic=false },x,y,w,h);
        b.FlatAppearance.BorderSize=0;
        b.Click+=(_,_)=>action();
        return b;
    }
    void Switch(Control p,CheckBox c,string text,int y,bool value)
    {
        c.Text=text; c.Font=Face(10,true); c.Checked=value; c.Cursor=Cursors.Hand;
        c.ForeColor=Light; c.FlatStyle=FlatStyle.Standard;
        At(p,c,0,y,550,34);
        c.CheckedChanged+=(_,_)=>RefreshPreview();
    }

    internal Studio(Settings current,bool setup,string? installPath=null,bool? startupState=null)
    {
        initial=current;
        originalStartup=startupState??Startup.Enabled;
        installResult=installPath;
        wizard=setup;
        order=(current.Order??Settings.Apps).ToArray();
        templates=current.Templates==null ? new() : new(current.Templates);
        field=details;
        SuspendLayout();
        AutoScaleDimensions=new SizeF(96,96);
        AutoScaleMode=AutoScaleMode.Dpi;
        AutoScroll=true;
        Font=Face(10);
        FormBorderStyle=FormBorderStyle.None;
        DoubleBuffered=true;
        MouseDown+=DragWindow;
        MaximizeBox=false;
        BackColor=Bg; ForeColor=Light;
        Text=setup ? "Set up AstraRPC" : "AstraRPC · Activity studio";
        StartPosition=FormStartPosition.CenterScreen;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ClientSize=new Size(636,710);
        var mast=At(this,new Skyline(),0,0,636,96);
        mast.MouseDown+=DragWindow;
        var min=ActionButton(mast,"−",540,14,34,34,()=>WindowState=FormWindowState.Minimized);
        var close=ActionButton(mast,"×",582,14,34,34,Close);
        foreach(var b in new[]{min,close}) {b.BackColor=Color.FromArgb(32,31,56);b.Font=Face(14);MakeRound(b,17);}
        min.AccessibleName="Minimize";close.AccessibleName="Close";
        string[] labels=["App priority","Activity","Privacy & login"];
        for(int i=0;i<3;i++)
        {
            int index=i;
            var tab=At(this,new StepTab {Text=labels[i]},42+i*184,96,184,46);
            tab.Click+=(_,_)=>Navigate(index);
            tabs[i]=tab;
            pages[i]=At(this,new Panel{BackColor=Bg},42,157,552,470);
        }
        BuildPriority(pages[0]);
        BuildEditor(pages[1]);
        BuildPrivacy(pages[2]);
        preview=At(pages[1],new PreviewPanel(),14,0,524,196);
        preview.Paint+=DrawCard;
        warning=Caption(this,"",40,634,270,66,9.5f,false,Muted);
        back=ActionButton(this,"Back",316,644,90,46,()=>Navigate(page-1));
        back.BackColor=Bg;
        save=ActionButton(this,"Save changes",418,644,176,46,Commit);
        save.BackColor=Accent;save.ForeColor=Bg;save.Font=Face(11,true);
        ready=true;
        Navigate(setup?0:1);
        ResumeLayout(true);
        var screen=Screen.FromControl(this).WorkingArea;
        if (Width>screen.Width || Height>screen.Height)
            Size=new Size(Math.Min(Width,screen.Width),Math.Min(Height,screen.Height));
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        if(Width>60&&Height>60)MakeRound(this,26);
    }

    void BuildPriority(Control p)
    {
        Caption(p,"Choose your priority",0,0,544,42,19,true);
        Caption(p,"Move an app up to show it first when several are open.",1,43,544,28,10.5f,false,Muted);
        for (int i=0;i<order.Length;i++)
        {
            int index=i;
            int y=74+i*43;
            Caption(p,$"{i+1:00}",2,y,36,38,10,false,Muted);
            marks[i]=At(p,new AppMark{Text=order[i]},42,y,38,38);
            names[i]=Caption(p,order[i],94,y,275,38,11.5f,true);
            var up=ActionButton(p,"↑",464,y,38,38,()=>Shift(index,-1));
            var down=ActionButton(p,"↓",512,y,38,38,()=>Shift(index,1));
            up.Enabled=i>0;down.Enabled=i<order.Length-1;
            up.AccessibleName="Move row "+(i+1)+" up"; down.AccessibleName="Move row "+(i+1)+" down";
        }
        Switch(p,custom,"Use this order",337,initial.Order!=null);
        custom.CheckedChanged+=(_,_)=>{reordered=true; RefreshPreview();};
        Switch(p,both,"Show Codex and Claude together",382,initial.Both);
        Switch(p,separate,"Use separate Discord cards",427,initial.Separate);
    }

    void Shift(int i,int delta)
    {
        int j=i+delta;
        (order[i],order[j])=(order[j],order[i]);
        names[i].Text=marks[i].Text=order[i]; names[j].Text=marks[j].Text=order[j];
        reordered=true; custom.Checked=true; RefreshPreview();
    }

    void BuildEditor(Control p)
    {
        var reset=ActionButton(p,"Reset card",428,209,111,38,()=>{templates.Remove(Key);LoadCard();});
        reset.BackColor=Bg;reset.ForeColor=Accent;
        card.Add(Settings.Apps);
        card.Add("Codex + Claude Code");
        card.AccessibleName="Card";source.AccessibleName="Placeholder source";
        source.Add("Codex","Claude Code");source.SelectedIndex=0;
        At(p,card,13,209,388,38);
        foreach (var t in new[]{details,state})
        {
            int y=t==details?259:312;
            t.AccessibleName=t==details?"First line":"Second line";
            var inset=At(p,new Sheet{BackColor=Surface,Radius=17},13,y,526,45);
            Caption(inset,t==details?"Line 1":"Line 2",14,6,66,31,9.5f,true,Muted);
            t.BorderStyle=BorderStyle.None;t.Font=new Font("Consolas",11);t.MaxLength=256;t.ForeColor=Light;t.BackColor=Surface;
            At(inset,t,83,13,425,22);
            t.Enter+=(_,_)=>inset.Invalidate();t.Leave+=(_,_)=>inset.Invalidate();
            t.Enter+=(_,_)=>field=t;
            t.TextChanged+=(_,_)=>{
                if(loading) return;
                templates[Key]=new(details.Text,state.Text);
                RefreshPreview();
            };
        }
        Caption(p,"Insert a field",13,367,200,34,10,true);
        At(p,source,362,367,175,34);
        string[] keys=["app","model","project","limit","remaining","reset","default"];
        for(int i=0;i<keys.Length;i++)
        {
            int k=i;
            int[] widths=[48,66,77,59,96,63,78];
            int x=13+widths.Take(i).Sum()+i*6;
            chips[i]=ActionButton(p,"{"+keys[i]+"}",x,413,widths[i],34,()=>{
                var token=keys[k];
                if(Key=="Combined" && token!="default") token=(source.SelectedIndex==0?"codex.":"claude.")+token;
                field.Focus();
                if(field.Text=="{default}")field.SelectAll();
                field.SelectedText="{"+token+"}";
            });
            chips[i].ForeColor=Accent;chips[i].Font=Face(9);
        }
        card.SelectedIndexChanged+=(_,_)=>LoadCard();
        card.SelectedIndex=0;
    }

    void BuildPrivacy(Control p)
    {
        Caption(p,"Make it yours",0,0,548,42,19,true);
        Caption(p,"Choose when AstraRPC runs and what others can see.",1,43,546,28,10.5f,false,Muted);
        Switch(p,startup,"Start with Windows",88,originalStartup);
        Caption(p,"Run silently in the system tray when you sign in.",1,119,490,24,10,false,Muted);
        Switch(p,project,"Show project name",157,initial.Project);
        Caption(p,"Only the folder name is shared.",1,188,490,24,10,false,Muted);
        Switch(p,limit,"Show 5-hour usage",226,initial.Limit);
        Caption(p,"Includes remaining quota and reset time.",1,257,490,24,10,false,Muted);
        Switch(p,idle,"Hide when idle",295,initial.Idle);
        Caption(p,"Minutes without mouse or keyboard input",1,332,350,34,10,false,Muted);
        minutes.Text=initial.Minutes.ToString();minutes.AccessibleName="Idle minutes";
        minutes.BackColor=Bg;minutes.ForeColor=Light;
        var counter=At(p,new Sheet {BackColor=Bg,Radius=17},441,332,62,34);
        At(counter,minutes,6,6,48,20);
        minutes.KeyPress+=(_,e)=>e.Handled=!char.IsControl(e.KeyChar)&&!char.IsAsciiDigit(e.KeyChar);
        var less=ActionButton(p,"−",397,332,36,34,()=>Adjust(-1));
        var more=ActionButton(p,"+",511,332,36,34,()=>Adjust(1));
        less.Enabled=more.Enabled=idle.Checked;
        idle.CheckedChanged+=(_,_)=>less.Enabled=more.Enabled=idle.Checked;
        Switch(p,pause,"Pause all activity",388,initial.Paused);
        Caption(p,"Hide every card until you turn sharing back on.",1,419,490,24,9.5f,false,Muted);
    }

    int TimeoutMinutes => int.TryParse(minutes.Text,out var value)?Math.Clamp(value,1,240):initial.Minutes;
    void Adjust(int delta)=>minutes.Text=Math.Clamp(TimeoutMinutes+delta,1,240).ToString();

    void LoadCard()
    {
        loading=true;
        var t=templates.GetValueOrDefault(Key)??new Template("{default}","{default}");
        details.Text=t.Details;state.Text=t.State;
        source.Visible=Key=="Combined";field=details;
        loading=false;RefreshPreview();
    }

    void Navigate(int index)
    {
        page=index;
        for(int i=0;i<3;i++)
        {
            pages[i].Visible=i==index;
            ((StepTab)tabs[i]).Selected=i==index;
            tabs[i].Invalidate();
        }
        back.Visible=index>0;
        save.Text=wizard?(page==2?(installResult!=null?"Install AstraRPC":"Finish setup"):"Continue  →"):"Save changes";
        RefreshPreview();
    }

    Settings Draft() => initial with {
        Both=both.Checked,Separate=separate.Checked,Order=custom.Checked?order:null,
        Preferred=reordered?null:initial.Preferred,Project=project.Checked,Limit=limit.Checked,
        Idle=idle.Checked,Minutes=TimeoutMinutes,Paused=pause.Checked,Templates=templates
    };

    void RefreshPreview()
    {
        if(!ready || loading)return;
        var draft=Draft();
        separate.Enabled=draft.Both;
        minutes.Enabled=draft.Idle;
        if(page==0 || card.Tag==null)
        {
            card.Tag=true;
            var top=draft.Preferred??draft.Order?.First()??"Codex";
            card.SelectedIndex=draft.Both && !draft.Separate && top is ("Codex" or "Claude Code")
                ? Settings.Apps.Length : Array.IndexOf(Settings.Apps,top);
        }
        warning.Text=page switch {
            0=>draft.Preferred!=null?"Overriding priority with "+draft.Preferred+".":draft.Order==null?"Automatic priority is on.":"Your custom order is active.",
            1=>draft.Paused?"Sharing is paused.":Key=="Combined"&&(!draft.Both||draft.Separate)?"The shared card is disabled.":"Preview uses sample data.\nText you type will be public.",
            _=>startup.Checked?"Starts when you sign in.":"Launch manually from Start."
        };
        warning.ForeColor=Muted;
        preview.Invalidate();
    }

    Card Sample()
    {
        var reset=DateTimeOffset.UtcNow.ToUnixTimeSeconds()+5041;
        var a=new Presence("Codex",default,"Orbit","gpt-6.3-astra",42,reset);
        var b=new Presence("Claude Code",default,"Nova","claude-sonnet-5-5",27,reset);
        Presence[] items=Key switch {
            "OpenBot"=>[new(Key,default,Model:"gpt-6.3-astra"){OtherModels=["claude-sonnet-5-5"]}],
            "Combined"=>[a,b],"Codex"=>[a],"Claude Code"=>[b],"ChatGPT"=>[new(Key,default)],_=>[new(Key,default,"Orbit")]
        };
        return (Draft() with { Separate=false }).Render(items).Single();
    }

    void Commit()
    {
        if(wizard && page<2){Navigate(page+1);return;}
        try
        {
            var json=JsonSerializer.Serialize(Draft());
            var validated=Settings.Parse(json);
            if(JsonSerializer.Serialize(Settings.Read())!=JsonSerializer.Serialize(initial))
                throw new IOException("Tray settings changed. Reopen Activity studio to reload them.");
            if(installResult!=null)
            {
                using(var output = new FileStream(installResult,FileMode.CreateNew,FileAccess.Write))
                    JsonSerializer.Serialize(output,new {StartAtLogin=startup.Checked,Settings=json});
                DialogResult=DialogResult.OK;
                return;
            }
            if(startup.Checked!=originalStartup)Startup.Set(startup.Checked);
            validated.Save();
            File.Delete(Settings.Pending);
            Close();
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException)
        {warning.Text=ex.Message;warning.ForeColor=Color.LightSalmon;}
    }

    public static int Test(bool render)
    {
        using var studio=new Studio(new Settings(),true,startupState:false);
        studio.Shift(2,-1);
        if(studio.Draft().Order?[1]!="ChatGPT")return 1;
        studio.Navigate(1);
        studio.card.SelectedIndex=0;
        studio.details.Text="{model} · {project}";
        if(studio.Sample().Details!="GPT 6.3 Astra")return 2;
        studio.project.Checked=true;
        if(!studio.Sample().Details.EndsWith("Orbit"))return 3;
        studio.idle.Checked=true;
        if(!studio.Draft().Idle)return 4;
        foreach (bool enabled in new[]{true,false})
        {
            string path=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N")+".json");
            try
            {
                using var testWindow=new Studio(Settings.Read(),true,path,!enabled);
                testWindow.startup.Checked=enabled;
                testWindow.Commit();
                testWindow.Commit();
                if(File.Exists(path))return 5;
                testWindow.Commit();
                using var result=JsonDocument.Parse(File.ReadAllText(path));
                if(result.RootElement.GetProperty("StartAtLogin").GetBoolean()!=enabled)return 6;
                Settings.Parse(result.RootElement.GetProperty("Settings").GetString()!);
            }
            finally { File.Delete(path); }
        }
        if(render)
        {
            using var window=new Studio(new Settings(),true,"preview",false);
            window.ShowInTaskbar=false;
            window.StartPosition=FormStartPosition.Manual;
            window.Location=new Point(-16000,-16000);
            window.Show();
            for(int i=0;i<3;i++)
            {
                window.Navigate(i);
                window.Refresh();
                using var image=new Bitmap(window.Width,window.Height);
                window.DrawToBitmap(image,new Rectangle(Point.Empty,window.Size));
                image.Save(i==1?"studio-native.png":$"studio-{i}.png");
            }
        }
        return 0;
    }
}
