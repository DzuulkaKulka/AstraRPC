using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

sealed partial class Studio
{
    static readonly Color Edge=Color.FromArgb(52,51,70);
    static void Round(Graphics g,RectangleF rect,float radius, Color fill,Color? stroke=null)
    {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var path=new GraphicsPath();
        path.AddRoundedRectangle(rect,new SizeF(2*radius,2*radius));
        using var brush=new SolidBrush(fill);
        g.FillPath(brush,path);
        if(stroke.HasValue)
        {
            using var pen=new Pen(stroke.Value);
            g.DrawPath(pen,path);
        }
    }

    sealed class Sheet : Panel
    {
        public int Radius=18;
        public Sheet() { DoubleBuffered=true; }
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g=e.Graphics;
            g.Clear(Parent?.BackColor??Bg);
            Round(g,new RectangleF(1,1,Width-2,Height-2),Radius*DeviceDpi/96f,BackColor,ContainsFocus&&Radius<12?Accent:Edge);
        }
    }

    class Pill : Button
    {
        public bool Selector;
        public Pill()
        {
            FlatStyle=FlatStyle.Flat;FlatAppearance.BorderSize=0;
            Cursor=Cursors.Hand;UseMnemonic=false;DoubleBuffered=true;
            BackColor=Soft;ForeColor=Light;Font=Face(9.5f,true);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            var scale=DeviceDpi/96f;
            g.Clear(Parent?.BackColor??Bg);
            bool hover=Enabled&&ClientRectangle.Contains(PointToClient(MousePosition));
            var color=hover ? ControlPaint.Light(BackColor,.10f) : BackColor;
            if(hover && MouseButtons==MouseButtons.Left)color=ControlPaint.Dark(color,.08f);
            Round(g,new RectangleF(1,1,Width-2,Height-2),Math.Min(Height/2-2,10*scale),color,
                Focused&&ShowFocusCues ? Accent : Selector ? Edge : null);
            var textBounds=ClientRectangle;
            if(Selector)textBounds.Inflate(-(int)(12*scale),0);
            if(Text is "↑" or "↓")
            {
                var x=Width/2f;
                var y=Height/2f;
                float d=(Text=="↑"?1:-1)*scale;
                using var arrow=new Pen(Enabled?Light:Color.FromArgb(100,97,125),1.7f*scale){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round};
                g.DrawLines(arrow,new PointF[]{new(x-5*scale,y+2*d),new(x,y-3*d),new(x+5*scale,y+2*d)});
                return;
            }
            TextRenderer.DrawText(g,Text,Font,textBounds,Enabled?ForeColor:Color.FromArgb(106,105,127),
                TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|
                (Selector?TextFormatFlags.Left:TextFormatFlags.HorizontalCenter));
            if(Selector)
            {
                float x=Width-19*scale,y=Height/2f;
                using var pen=new Pen(Accent,1.6f*scale);
                g.DrawLines(pen,new PointF[]{new(x-4*scale,y-2*scale),new(x,y+2*scale),new(x+4*scale,y-2*scale)});
            }
        }
    }

    sealed class Picker : Pill
    {
        readonly ContextMenuStrip list=new(){ShowImageMargin=false,ShowCheckMargin=false,
            BackColor=Soft,ForeColor=Light,Renderer=new DarkMenu(),Font=Face(10)};
        public event EventHandler? SelectedIndexChanged;
        int index=-1;
        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public int SelectedIndex
        {
            get=>index;
            set
            {
                if(value==index)return;
                index=value;
                Text=list.Items[index].Text;
                SelectedIndexChanged?.Invoke(this,EventArgs.Empty);
            }
        }
        public Picker()
        {
            Selector=true;
            BackColor=Bg;
            Click+=(_,_)=>{
                foreach(ToolStripItem item in list.Items)
                {
                    item.AutoSize=false;
                    item.Size=new Size(Width-4,32*DeviceDpi/96);
                    item.ForeColor=item.Text==Text?Accent:Light;
                }
                list.Show(this,new Point(0,Height));
            };
        }
        public void Add(params string[] values)
        {
            foreach(var value in values)
            {
                int i=list.Items.Count;
                list.Items.Add(value,null,(_,_)=>SelectedIndex=i);
            }
        }
        protected override void Dispose(bool disposing)
        {
            if(disposing)list.Dispose();
            base.Dispose(disposing);
        }
    }

    sealed class DarkMenu : ToolStripProfessionalRenderer
    {
        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            using var brush=new SolidBrush(e.Item.Selected?Color.FromArgb(67,56,107):Soft);
            e.Graphics.FillRectangle(brush,new Rectangle(Point.Empty,e.Item.Size));
        }
        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) {}
    }

    sealed class ToggleSwitch : CheckBox
    {
        public ToggleSwitch()
        {
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|ControlStyles.OptimizedDoubleBuffer,true);
            UseMnemonic=false;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            g.Clear(BackColor);
            float s=DeviceDpi/96f;
            float w=40*s,h=22*s,x=Width-w-2*s,y=(Height-h)/2;
            var hover=Enabled&&ClientRectangle.Contains(PointToClient(MousePosition));
            var track=Checked?Accent:Color.FromArgb(68,67,86);
            if(!Enabled)track=Soft;
            Round(g,new RectangleF(x,y,w,h),h/2,track,Focused&&ShowFocusCues?Light:null);
            using var dot=new SolidBrush(!Enabled?Muted:Checked?Bg:Light);
            g.FillEllipse(dot,x+(Checked?w-h:0)+3*s,y+3*s,h-6*s,h-6*s);
            TextRenderer.DrawText(g,Text,Font,new Rectangle(0,0,(int)x,Height),
                !Enabled?Muted:hover?Accent:Light,TextFormatFlags.Left|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
        }
    }

    static readonly string[] Glyphs=[">_","✴","◎","◩","△"];
    static readonly Color[] Colors=[Color.FromArgb(129,125,255),Color.FromArgb(245,150,106),
        Green,Color.FromArgb(208,206,227),Color.FromArgb(110,187,255)];

    sealed class AppMark : Control
    {
        public AppMark() { DoubleBuffered=true; }
        protected override void OnPaint(PaintEventArgs e)
        {
            int i=Array.IndexOf(Settings.Apps,Text);
            if(i<0)return;
            var g=e.Graphics;
            Round(g,new RectangleF(1,1,Width-2,Height-2),Width*.29f,Color.FromArgb(37,Colors[i]));
            using var f=Face(i==0?9:13,true);
            TextRenderer.DrawText(g,Glyphs[i],f,ClientRectangle,Colors[i],
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);
        }
        protected override void OnTextChanged(EventArgs e){base.OnTextChanged(e);Invalidate();}
    }

    [DllImport("user32.dll")] static extern bool ReleaseCapture();
    [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr w,IntPtr l);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr hwnd,int attr,ref int value,int size);

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        int rounded=2;
        DwmSetWindowAttribute(Handle,33,ref rounded,sizeof(int));
    }

    void DragWindow(object? sender,MouseEventArgs e)
    {
        if(e.Button!=MouseButtons.Left)return;
        ReleaseCapture();
        SendMessage(Handle,0xA1,2,0);
    }
}
