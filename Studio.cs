using System.Drawing.Drawing2D;
using System.Text.Json;

sealed class Studio : Form
{
    static readonly Color Bg = Color.FromArgb(16,16,24), Surface = Color.FromArgb(28,28,40),
        Soft = Color.FromArgb(43,42,59), Light = Color.FromArgb(244,242,255),
        Muted = Color.FromArgb(178,177,197), Accent = Color.FromArgb(192,172,255),
        Green = Color.FromArgb(124,227,189);
    readonly Settings initial;
    readonly string[] order;
    readonly Dictionary<string,Template> templates;
    readonly bool wizard;
    readonly Panel[] pages = new Panel[3];
    readonly Button[] tabs = new Button[3];
    readonly Label[] names = new Label[5];
    readonly CheckBox custom = new(), both = new(), separate = new(), project = new(),
        limit = new(), idle = new(), pause = new();
    readonly NumericUpDown minutes = new() { Minimum=1, Maximum=240 };
    readonly ComboBox card = new(), source = new();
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
        var b = At(parent,new Button { Text=title,FlatStyle=FlatStyle.Flat,BackColor=Soft,ForeColor=Light,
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

    internal Studio(Settings current,bool setup)
    {
        initial=current;
        wizard=setup;
        order=(current.Order??Settings.Apps).ToArray();
        templates=current.Templates==null ? new() : new(current.Templates);
        field=details;
        SuspendLayout();
        AutoScaleDimensions=new SizeF(96,96);
        AutoScaleMode=AutoScaleMode.Dpi;
        AutoScroll=true;
        Font=Face(10);
        FormBorderStyle=FormBorderStyle.FixedSingle;
        MaximizeBox=false;
        BackColor=Bg; ForeColor=Light;
        Text=setup ? "Set up AstraRPC" : "AstraRPC · Activity studio";
        StartPosition=FormStartPosition.CenterScreen;
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ClientSize=new Size(918,622);
        Caption(this,"✦",24,10,44,50,22,true,Accent).AutoEllipsis=false;
        Caption(this,"AstraRPC",68,13,150,44,16,true);
        Caption(this,setup?"FIRST-TIME SETUP":"ACTIVITY STUDIO",720,16,186,38,10,true,Accent);
        string[] labels=["App priority","Activity editor","Privacy & idle"];
        for(int i=0;i<3;i++)
        {
            int index=i;
            tabs[i]=ActionButton(this,$"0{i+1}    {labels[i]}",24+i*166,70,158,38,()=>Navigate(index));
            pages[i]=At(this,new Panel{BackColor=Surface},24,120,490,424);
        }
        BuildPriority(pages[0]);
        BuildEditor(pages[1]);
        BuildPrivacy(pages[2]);
        var right=At(this,new Panel{BackColor=Surface},532,120,362,424);
        Caption(right,"Discord preview",20,10,192,42,13,true);
        Caption(right,"SAMPLE DATA",242,13,116,36,9,true,Green);
        preview=At(right,new Panel{BackColor=Color.FromArgb(33,33,38)},18,60,326,268);
        preview.Paint+=DrawCard;
        note=Caption(right,"",20,332,322,78,9.5f,false,Muted);
        warning=Caption(this,"",24,550,550,64,9.5f,false,Muted);
        back=ActionButton(this,"Back",600,563,104,40,()=>Navigate(page-1));
        save=ActionButton(this,"Save changes",716,563,178,40,Commit);
        save.BackColor=Accent;save.ForeColor=Bg;
        ready=true;
        Navigate(setup?0:1);
        ResumeLayout(true);
        var screen=Screen.FromControl(this).WorkingArea;
        if (Width>screen.Width || Height>screen.Height)
            Size=new Size(Math.Min(Width,screen.Width),Math.Min(Height,screen.Height));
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
            names[i]=Caption(p,order[i],66,y,264,34,11,true);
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
        names[i].Text=order[i]; names[j].Text=order[j];
        reordered=true; custom.Checked=true; RefreshPreview();
    }

    void BuildEditor(Control p)
    {
        Caption(p,"Design your activity",22,10,300,38,15,true);
        ActionButton(p,"Reset card",356,16,110,30,()=>{templates.Remove(Key);LoadCard();});
        foreach(var c in new[]{card,source})
        {
            c.DropDownStyle=ComboBoxStyle.DropDownList; c.BackColor=Soft;c.ForeColor=Light;c.FlatStyle=FlatStyle.Flat;
            c.DrawMode=DrawMode.OwnerDrawFixed;
            c.DrawItem+=(_,e)=>{
                if(e.Index<0)return;
                var bg=(e.State & DrawItemState.Selected)!=0 ? Color.FromArgb(63,49,102) : Soft;
                using var brush=new SolidBrush(bg);
                e.Graphics.FillRectangle(brush,e.Bounds);
                TextRenderer.DrawText(e.Graphics,c.Items[e.Index]?.ToString(),c.Font,e.Bounds,Light,
                    TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
            };
        }
        card.Items.AddRange(Settings.Apps);
        card.Items.Add("Codex + Claude Code");
        card.AccessibleName="Card";source.AccessibleName="Placeholder source";
        source.Items.AddRange(["Codex","Claude Code"]);source.SelectedIndex=0;
        At(p,card,24,57,442,30);
        foreach (var t in new[]{details,state})
        {
            int y=t==details?94:157;
            t.AccessibleName=t==details?"First line":"Second line";
            Caption(p,t.AccessibleName,22,y,400,24,9,true,Muted);
            var inset=At(p,new Panel{BackColor=Bg},24,y+26,442,33);
            t.BorderStyle=BorderStyle.None;t.Font=new Font("Consolas",11);t.MaxLength=256;t.ForeColor=Light;t.BackColor=Bg;
            At(inset,t,9,7,424,21);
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
        Caption(p,"Privacy & idle",22,10,450,38,15,true);
        Switch(p,project,"Show project name",61,initial.Project);
        Caption(p,"Only the folder name is shared.",42,91,420,24,9.5f,false,Muted);
        Switch(p,limit,"Show 5-hour usage",132,initial.Limit);
        Caption(p,"Includes remaining quota and reset time.",42,162,420,24,9.5f,false,Muted);
        Switch(p,idle,"Hide when idle",207,initial.Idle);
        Caption(p,"Minutes without keyboard or mouse input",42,243,326,30,9.5f,false,Muted);
        minutes.Value=initial.Minutes;minutes.AccessibleName="Idle minutes";
        minutes.BackColor=Soft;minutes.ForeColor=Light;
        At(p,minutes,380,245,80,30);
        Switch(p,pause,"Pause all activity",310,initial.Paused);
        Caption(p,"Hide all cards until you switch sharing back on.",42,340,416,42,9.5f,false,Muted);
    }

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
        save.Text=wizard?(page==2?"Finish setup":"Next  →"):"Save changes";
        RefreshPreview();
    }

    Settings Draft() => initial with {
        Both=both.Checked,Separate=separate.Checked,Order=custom.Checked?order:null,
        Preferred=reordered?null:initial.Preferred,Project=project.Checked,Limit=limit.Checked,
        Idle=idle.Checked,Minutes=(int)minutes.Value,Paused=pause.Checked,Templates=templates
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
        using var baseBrush=new SolidBrush(Bg);
        g.FillEllipse(baseBrush,16,45,58,58);Draw("✦",34,27,52,48,Accent);
        using var dot=new SolidBrush(Green);g.FillEllipse(dot,59,86,14,14);
        Draw("Your profile",15,83,81,220,Light,true);
        using var box=new SolidBrush(Color.FromArgb(46,46,54));
        g.FillRectangle(box,12,116,302,140);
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
            validated.Save();
            File.Delete(Settings.Pending);
            Close();
        }
        catch(Exception ex) when(ex is IOException or UnauthorizedAccessException or JsonException)
        {warning.Text=ex.Message;warning.ForeColor=Color.LightSalmon;}
    }

    public static int Test(bool render)
    {
        using var studio=new Studio(new Settings(),true);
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
        if(render)
        {
            using var window=new Studio(new Settings(),false);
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
