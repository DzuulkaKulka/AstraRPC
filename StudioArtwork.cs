using System.Drawing.Drawing2D;

sealed partial class Studio
{
    static void MakeRound(Control c,int radius)
    {
        using var path=new GraphicsPath();
        int d=Math.Min(Math.Min(c.Width,c.Height),2*radius*c.DeviceDpi/96);
        path.AddRoundedRectangle(c.ClientRectangle,new Size(d,d));
        c.Region=new Region(path);
    }

    sealed class PreviewPanel : Panel
    {
        public PreviewPanel()=>DoubleBuffered=true;
    }

    sealed class StepTab : Button
    {
        public bool Selected;
        public StepTab(){DoubleBuffered=true;Cursor=Cursors.Hand;Font=Face(10,true);}
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            g.Clear(Bg);
            bool active=Selected||Focused&&ShowFocusCues;
            TextRenderer.DrawText(g,Text,Font,ClientRectangle,active?Accent:Muted,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPrefix);
            float s=DeviceDpi/96f;
            Round(g,new(0,Height-2*s,Width,2*s),s,Edge);
            if(active)Round(g,new(Width*.21f,Height-4*s,Width*.58f,4*s),2*s,Accent);
        }
    }

    static void Write(Graphics g,string value,float x,float y,float width,float size,Color color,bool bold=false)
    {
        using var font=new Font("Segoe UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        using var ink=new SolidBrush(color);
        using var format=new StringFormat{Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap};
        g.DrawString(value,font,ink,new RectangleF(x,y,width,size*1.65f),format);
    }

    static void Landscape(Graphics g,int w,int h,Color baseColor)
    {
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var sky=new LinearGradientBrush(new Rectangle(0,0,w,h),Color.FromArgb(29,25,57),Color.FromArgb(131,105,203),20);
        g.FillRectangle(sky,0,0,w,h);
        var random=new Random(42);
        for(int i=0;i<78;i++)
        {
            float r=i%7==0?2:1;
            g.FillEllipse(Brushes.Lavender,random.Next(w/3,w),random.Next(h),r,r);
        }
        float x=w*.72f,y=h*.54f;
        for(int i=6;i>0;i--)
        {
            float r=h*(.22f+i*.052f);
            using var glow=new SolidBrush(Color.FromArgb(13,Color.Lavender));
            g.FillEllipse(glow,x-r,y-r,2*r,2*r);
        }
        g.FillEllipse(Brushes.LavenderBlush,x-h*.21f,y-h*.21f,h*.42f,h*.42f);
        using var orbit=new Pen(Color.FromArgb(95,Color.White),.85f);
        g.DrawBezier(orbit,w*.33f,h,w*.66f,-h*.35f,w*.72f,h*1.35f,w,0);
        for(int i=0;i<3;i++)
        {
            using var ridge=new GraphicsPath();
            float t=h*(.68f+i*.12f);
            ridge.AddBezier(0,t,w*.35f,t-h*.40f,w*.48f,t+h*.29f,w*.66f,t);
            ridge.AddBezier(w*.66f,t,w*.78f,t-h*.24f,w*.83f,t+h*.19f,w,t-h*(.27f-i*.11f));
            ridge.AddLine(w,h,0,h);
            using var layer=new SolidBrush(i==2?baseColor:Color.FromArgb(155,35+i*6,28,77));
            g.FillPath(layer,ridge);
        }
    }

    sealed class Skyline : Panel
    {
        public Skyline()=>DoubleBuffered=true;
        protected override void OnPaint(PaintEventArgs e)
        {
            var g=e.Graphics;
            g.ScaleTransform(Width/636f,Height/96f);
            Landscape(g,636,96,Bg);
            g.FillPolygon(Brushes.Lavender,new Point[]{new(57,21),new(62,37),new(78,42),new(62,47),
                new(57,63),new(52,47),new(36,42),new(52,37)});
            g.FillEllipse(Brushes.White,70,25,5,5);
            Write(g,"AstraRPC",85,22,230,28,Light,true);
        }
    }

    void DrawCard(object? sender,PaintEventArgs e)
    {
        var g=e.Graphics;
        g.Clear(Bg);
        g.ScaleTransform(preview.Width/524f,preview.Height/196f);
        var data=Sample();
        var charcoal=Color.FromArgb(34,34,40);
        Round(g,new(1,1,522,194),24,charcoal);
        var saved=g.Save();
        using var banner=new GraphicsPath();
        banner.AddRoundedRectangle(new Rectangle(1,1,522,108),new Size(48,48));
        g.SetClip(banner);
        g.IntersectClip(new Rectangle(0,0,524,52));
        Landscape(g,524,52,charcoal);
        g.Restore(saved);

        using var rim=new SolidBrush(charcoal);
        g.FillEllipse(rim,16,24,60,60);
        g.FillEllipse(Brushes.Lavender,20,28,52,52);
        g.FillPolygon(rim,new Point[]{new(30,53),new(31,39),new(41,46),new(51,46),new(61,39),new(62,53)});
        g.FillEllipse(rim,30,46,32,21);
        foreach(int x in new[]{38,51})g.FillEllipse(Brushes.White,x,53,3,5);
        g.FillEllipse(rim,56,62,18,18);
        g.FillEllipse(Brushes.MediumSpringGreen,59,65,12,12);
        Write(g,"Your profile",82,55,280,17,Light,true);
        Write(g,"PREVIEW",440,60,80,11,Muted,true);
        Round(g,new(14,88,496,94),17,Color.FromArgb(48,48,55));
        DrawLogo(g,data.App,30,105,60);
        Write(g,data.App,102,94,392,16,Light,true);
        Write(g,data.Details,102,116,392,14,Light);
        Write(g,data.State??"",102,136,392,14,Light);
        using var time=new Pen(Green,1.4f);
        g.DrawEllipse(time,106,161,11,11);
        g.DrawLines(time,new Point[]{new(111,163),new(111,167),new(114,168)});
        Write(g,"12:04",121,157,120,13,Green,true);
    }

    static void DrawLogo(Graphics g,string name,float x,float y,float size)
    {
        int i=Math.Max(0,Array.IndexOf(Settings.Apps,name));
        var saved=g.Save();
        g.TranslateTransform(x,y);
        g.ScaleTransform(size/60,size/60);
        Round(g,new(1,1,58,58),19,i==0?Color.White:Color.FromArgb(45,Colors[i]));
        if(i==0)
        {
            using var cloud=new LinearGradientBrush(new Rectangle(6,7,48,47),Color.FromArgb(184,178,255),Color.FromArgb(67,100,255),80);
            g.FillEllipse(cloud,8,18,35,32);
            g.FillEllipse(cloud,18,10,32,33);
            g.FillEllipse(cloud,21,21,31,29);
            using var pen=new Pen(Color.White,3.8f){LineJoin=LineJoin.Round,StartCap=LineCap.Round,EndCap=LineCap.Round};
            g.DrawLines(pen,new Point[]{new(21,24),new(27,32),new(21,40)});
            g.DrawLine(pen,32,40,40,40);
        }
        else if(i==1)
        {
            g.TranslateTransform(30,30);
            using var ray=new Pen(Colors[i],4.7f){EndCap=LineCap.Round};
            for(int j=0;j<13;j++){g.DrawLine(ray,0,0,0,j%2==0?19:16);g.RotateTransform(360f/13);}
        }
        else
        {
            using var f=new Font("Segoe UI Symbol",32,FontStyle.Bold,GraphicsUnit.Pixel);
            using var brush=new SolidBrush(Colors[i]);
            using var format=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center};
            g.DrawString(Glyphs[i],f,brush,new RectangleF(0,0,60,60),format);
        }
        g.Restore(saved);
    }
}
