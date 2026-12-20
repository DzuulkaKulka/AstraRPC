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
    readonly AppMark[] marks=new AppMark[5];
    readonly ToggleSwitch startup=new();
    readonly bool originalStartup;
    readonly Panel[] pages = new Panel[3];
    readonly Button[] tabs = new Button[3];
    readonly Label[] names = new Label[5];
    readonly ToggleSwitch custom = new(), both = new(), separate = new(), project = new(),
        limit = new(), idle = new(), pause = new();
    readonly TextBox minutes = new() { MaxLength=3, BorderStyle=BorderStyle.None, TextAlign=HorizontalAlignment.Center };
    readonly Picker card = new(), source = new();
    readonly TextBox details = new(), state = new();
    readonly Button[] chips = new Button[7];
    readonly Label note, warning;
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
        At(p,c,24,y,442,30);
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
        ClientSize=new Size(918,622);
        Caption(this,"✦",24,10,44,50,23,true,Accent).MouseDown+=DragWindow;
        Caption(this,"AstraRPC",68,13,140,44,16,true).MouseDown+=DragWindow;
        Caption(this,setup?" /   Setup":" /   Activity studio",177,16,268,40,11,false,Muted).MouseDown+=DragWindow;
        var min=ActionButton(this,"−",814,16,36,35,()=>WindowState=FormWindowState.Minimized);
        var close=ActionButton(this,"×",856,16,36,35,Close);
        foreach(var b in new[]{min,close}) {b.BackColor=Surface;b.Font=Face(14);}
        min.AccessibleName="Minimize";close.AccessibleName="Close";
        string[] labels=["App priority","Activity editor","Privacy & login"];
        for(int i=0;i<3;i++)
        {
            int index=i;
            tabs[i]=ActionButton(this,$"0{i+1}    {labels[i]}",24+i*166,70,158,38,()=>Navigate(index));
            pages[i]=At(this,new Sheet{BackColor=Surface},24,120,490,424);
        }
        BuildPriority(pages[0]);
        BuildEditor(pages[1]);
        BuildPrivacy(pages[2]);
        var right=At(this,new Sheet{BackColor=Surface},532,120,362,424);
        Caption(right,"Discord preview",20,10,192,42,13,true);
        Caption(right,"SAMPLE DATA",242,13,116,36,9,true,Green);
        preview=At(right,new Panel{BackColor=Color.FromArgb(33,33,38)},18,60,326,268);
        preview.Paint+=DrawCard;
        preview.Resize+=(_,_)=>ClipPreview();
        ClipPreview();
        note=Caption(right,"",20,332,322,78,9.5f,false,Muted);
        warning=Caption(this,"",24,550,550,64,9.5f,false,Muted);
        back=ActionButton(this,"Back",600,563,104,40,()=>Navigate(page-1));
        save=ActionButton(this,"Save changes",716,563,178,40,Commit);
        save.BackColor=Accent;save.ForeColor=Bg;save.Font=Face(10.5f,true);
        ready=true;
        Navigate(setup?0:1);
        ResumeLayout(true);
        var screen=Screen.FromControl(this).WorkingArea;
        if (Width>screen.Width || Height>screen.Height)
            Size=new Size(Math.Min(Width,screen.Width),Math.Min(Height,screen.Height));
    }

    void ClipPreview()
    {
        using var shape=new GraphicsPath();
        shape.AddRoundedRectangle(new RectangleF(0,0,preview.Width,preview.Height),new SizeF(28,28));
        var old=preview.Region;
        preview.Region=new Region(shape);
        old?.Dispose();
    }

    void BuildPriority(Control p)
    {
        Caption(p,"Which app goes first?",22,10,450,38,15,true);
        Caption(p,"Move an app up to give it priority when several are open.",22,48,450,26,9.5f,false,Muted);
        for (int i=0;i<order.Length;i++)
        {
            int index=i;
            int y=84+i*42;
            Caption(p,$"{i+1:00}",24,y,36,34,10,true,Accent);
            marks[i]=At(p,new AppMark{Text=order[i]},60,y+1,32,32);
            names[i]=Caption(p,order[i],102,y,248,34,10.5f,true);
            var up=ActionButton(p,"↑",371,y,42,32,()=>Shift(index,-1));
            var down=ActionButton(p,"↓",421,y,42,32,()=>Shift(index,1));
            up.Enabled=i>0;down.Enabled=i<order.Length-1;
            up.AccessibleName="Move row "+(i+1)+" up"; down.AccessibleName="Move row "+(i+1)+" down";
        }
        Switch(p,custom,"Use this order",304,initial.Order!=null);
        custom.CheckedChanged+=(_,_)=>{reordered=true; RefreshPreview();};
        Switch(p,both,"Show Codex and Claude together",341,initial.Both);
        Switch(p,separate,"Use separate Discord cards",378,initial.Separate);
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
        Caption(p,"Design your activity",22,10,300,38,15,true);
        ActionButton(p,"Reset card",356,16,110,30,()=>{templates.Remove(Key);LoadCard();});
        card.Add(Settings.Apps);
        card.Add("Codex + Claude Code");
        card.AccessibleName="Card";source.AccessibleName="Placeholder source";
        source.Add("Codex","Claude Code");source.SelectedIndex=0;
        At(p,card,24,55,442,36);
        foreach (var t in new[]{details,state})
        {
            int y=t==details?94:157;
            t.AccessibleName=t==details?"First line":"Second line";
            Caption(p,t.AccessibleName,22,y,400,24,9,true,Muted);
            var inset=At(p,new Sheet{BackColor=Bg,Radius=9},24,y+26,442,33);
            t.BorderStyle=BorderStyle.None;t.Font=new Font("Consolas",11);t.MaxLength=256;t.ForeColor=Light;t.BackColor=Bg;
            At(inset,t,11,7,420,21);
            t.Enter+=(_,_)=>inset.Invalidate();t.Leave+=(_,_)=>inset.Invalidate();
            t.Enter+=(_,_)=>field=t;
            t.TextChanged+=(_,_)=>{
                if(loading) return;
                templates[Key]=new(details.Text,state.Text);
                RefreshPreview();
            };
        }
        Caption(p,"Insert a field",22,227,190,32,10,true);
        At(p,source,290,230,176,29);
        string[] keys=["app","model","project","limit","remaining","reset","default"];
        for(int i=0;i<keys.Length;i++)
        {
            int k=i;
            int w=i<4?106:144;
            chips[i]=ActionButton(p,"{"+keys[i]+"}",24+(i<4?i*112:(i-4)*149),270+i/4*38,w,32,()=>{
                var token=keys[k];
                if(Key=="Combined" && token!="default") token=(source.SelectedIndex==0?"codex.":"claude.")+token;
                field.Focus();
                if(field.Text=="{default}")field.SelectAll();
                field.SelectedText="{"+token+"}";
            });
            chips[i].ForeColor=Accent;
        }
        Caption(p,"Click a line, then a field. {default} restores the built-in text. Missing or private fields stay empty. Custom text is public.",22,347,444,62,9.5f,false,Muted);
        card.SelectedIndexChanged+=(_,_)=>LoadCard();
        card.SelectedIndex=0;
    }

    void BuildPrivacy(Control p)
    {
        Caption(p,"Privacy & login",22,10,450,38,15,true);
        Switch(p,startup,"Start with Windows",53,originalStartup);
        Caption(p,"Run silently in the system tray when you sign in.",22,81,434,25,9.5f,false,Muted);
        Switch(p,project,"Show project name",119,initial.Project);
        Caption(p,"Only the folder name is shared.",22,147,434,25,9.5f,false,Muted);
        Switch(p,limit,"Show 5-hour usage",185,initial.Limit);
        Caption(p,"Includes remaining quota and reset time.",22,213,434,25,9.5f,false,Muted);
        Switch(p,idle,"Hide when idle",251,initial.Idle);
        Caption(p,"Minutes without mouse or keyboard input",22,285,300,32,9.5f,false,Muted);
        minutes.Text=initial.Minutes.ToString();minutes.AccessibleName="Idle minutes";
        minutes.BackColor=Bg;minutes.ForeColor=Light;
        var counter=At(p,new Sheet {BackColor=Bg,Radius=10},365,286,60,32);
        At(counter,minutes,6,6,48,20);
        minutes.KeyPress+=(_,e)=>e.Handled=!char.IsControl(e.KeyChar)&&!char.IsAsciiDigit(e.KeyChar);
        var less=ActionButton(p,"−",326,286,34,32,()=>Adjust(-1));
        var more=ActionButton(p,"+",430,286,34,32,()=>Adjust(1));
        less.Enabled=more.Enabled=idle.Checked;
        idle.CheckedChanged+=(_,_)=>less.Enabled=more.Enabled=idle.Checked;
        Switch(p,pause,"Pause all activity",342,initial.Paused);
        Caption(p,"Hide every card until you turn sharing back on.",22,370,430,25,9.5f,false,Muted);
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
            tabs[i].BackColor=i==index?Color.FromArgb(63,49,102):Surface;
            tabs[i].ForeColor=i==index?Accent:Muted;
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
        note.Text=draft.Paused?"Sharing is paused. This preview stays private.":
            Key=="Combined" && (!draft.Both || draft.Separate)?"Select a shared card on the priority tab to use this template.":
            "Sample values only. Discord controls the app icon and title. Your draft stays private until you save.";
        warning.Text=page==0?(draft.Preferred!=null?"Priority override: "+draft.Preferred+". Moving a row clears it.":
            draft.Order==null?"Automatic priority favors Codex and Claude Code.":"The highest running app in the list takes priority."):
            "Changes apply to your Discord activity after saving.";
        if(page==2 && installResult!=null)warning.Text="Installs for your account. You can change these settings later.";
        warning.ForeColor=Muted;
        preview.Invalidate();
    }

    Card Sample()
    {
        var reset=DateTimeOffset.UtcNow.ToUnixTimeSeconds()+5041;
        var a=new Presence("Codex",default,"Orbit","gpt-6.3-astra",42,reset);
        var b=new Presence("Claude Code",default,"Nova","claude-sonnet-5-5",27,reset);
        Presence[] items=Key switch {
            "Combined"=>[a,b],"Codex"=>[a],"Claude Code"=>[b],"ChatGPT"=>[new(Key,default)],_=>[new(Key,default,"Orbit")]
        };
        return (Draft() with { Separate=false }).Render(items).Single();
    }

    void DrawCard(object? sender,PaintEventArgs e)
    {
        var c=Sample();var g=e.Graphics;
        g.ScaleTransform(preview.Width/326f,preview.Height/268f);
        g.SmoothingMode=SmoothingMode.AntiAlias;
        void Draw(string value,float size,float x,float y,float width,Color color,bool bold=false)
        {
            using var f=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
            using var brush=new SolidBrush(color);
            using var format=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap};
            g.DrawString(value,f,brush,new RectangleF(x,y,width,size*1.65f),format);
        }
        using var sky=new LinearGradientBrush(new Rectangle(0,0,326,75),Color.FromArgb(41,32,82),Color.FromArgb(164,132,246),20f);
        g.FillRectangle(sky,0,0,326,75);
        using var pen=new Pen(Color.FromArgb(110,235,230,255));
        var saved=g.Save();g.RotateTransform(-12);g.DrawEllipse(pen,-44,57,410,39);g.Restore(saved);
        Draw("✦",32,238,8,66,Light);
        Draw("✦",14,170,33,36,Accent);
        Draw("✦",10,289,12,24,Green);
        using var baseBrush=new SolidBrush(Bg);
        g.FillEllipse(baseBrush,16,45,58,58);Draw("✦",34,27,52,48,Accent);
        using var dot=new SolidBrush(Green);g.FillEllipse(dot,59,86,14,14);
        Draw("Your profile",15,83,81,220,Light,true);
        using var box=new SolidBrush(Color.FromArgb(46,46,54));
        Round(g,new RectangleF(12,116,302,140),12,box.Color);
        Draw("Playing",13,23,125,240,Light,true);
        using var tile=new SolidBrush(c.App=="Claude Code"?Color.FromArgb(196,102,72):Color.FromArgb(104,88,223));
        g.FillEllipse(tile,23,163,53,53);
        Draw(c.App=="Codex"?">_":c.App[..1],21,35,173,46,Light,true);
        Draw(c.App,16,85,150,220,Light,true);
        Draw(c.Details,12,83,176,228,Light);
        Draw(c.State??"",12,83,197,228,Light);
        Draw("◷  12:48",13,85,222,210,Green,true);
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
