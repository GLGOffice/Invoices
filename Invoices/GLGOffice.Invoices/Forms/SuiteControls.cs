using System.Drawing.Drawing2D;

// The two WinForms hosts carry the same source so that either can build offline.
internal static partial class Luna
{
    // Use one vertical centre for the image, dot and text, also at odd row heights.
    internal static int CenterY(Rectangle row,int height) =>
        row.Top + Math.Max(0,(row.Height-height+1)/2);
    internal static Rectangle CenterIcon(Rectangle row,int x,int requested)
    {
        int side=Math.Clamp(requested,0,Math.Max(0,row.Height));
        return new Rectangle(x,CenterY(row,side),side,side);
    }

    public static readonly Color Blue=Color.FromArgb(64,123,194);
    public static readonly Color Green=Color.FromArgb(28,137,65);
    public static readonly Color Amber=Color.FromArgb(210,120,10);
    public static readonly Color Red=Color.FromArgb(182,43,24);
    public static readonly Color Slate=Color.FromArgb(101,112,134);
    internal static Color Mix(Color a,Color b,int percent) => Color.FromArgb(
        (a.R*(100-percent)+b.R*percent)/100,(a.G*(100-percent)+b.G*percent)/100,(a.B*(100-percent)+b.B*percent)/100);

    internal static void Shine(Graphics g,Rectangle r,Color start,Color upper,Color lower,Color end)
    {
        if(r.Width<=0||r.Height<=0)return;
        using var brush=new LinearGradientBrush(r,start,end,LinearGradientMode.Vertical){
            InterpolationColors=new ColorBlend{
                Colors=[start,upper,lower,end],Positions=[0f,.46f,.5f,1f]
            }};
        g.FillRectangle(brush,r);
    }
    internal static void Chrome(Graphics g,Rectangle r,bool gold=false)
    {
        if(gold)Shine(g,r,Color.FromArgb(255,254,230),Color.FromArgb(255,232,164),
            Color.FromArgb(255,206,104),Color.FromArgb(255,230,150));
        else Shine(g,r,Color.FromArgb(248,252,255),Color.FromArgb(220,235,253),
            Color.FromArgb(204,224,249),Color.FromArgb(224,237,253));
    }
    internal static void Rim(Graphics g,Rectangle r,Color color)
    {
        if(r.Width<=3||r.Height<=3)return;
        using var edge=new Pen(color);
        g.DrawRectangle(edge,r.X,r.Y,r.Width-1,r.Height-1);
        g.DrawLine(Pens.White,r.X+1,r.Y+1,r.Right-2,r.Y+1);
        g.DrawLine(Pens.White,r.X+1,r.Y+1,r.X+1,r.Bottom-2);
    }
    internal static void Dot(Graphics g,Rectangle spot,Color color)
    {
        var previous=g.SmoothingMode;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var brush=new LinearGradientBrush(spot,Mix(color,Color.White,68),color,LinearGradientMode.Vertical);
        using var edge=new Pen(Mix(color,Color.Black,30));
        g.FillEllipse(brush,spot);
        g.DrawEllipse(edge,spot);
        g.FillEllipse(Brushes.White,spot.X+spot.Width/4,spot.Y+spot.Height/6,spot.Width/3,spot.Height/3);
        g.SmoothingMode=previous;
    }

    internal static bool Contrast => SystemInformation.HighContrast;
    internal static Color Ink => Contrast ? SystemColors.WindowText : Color.FromArgb(31,55,85);
    internal static Color Subtle => Contrast ? SystemColors.WindowText : Color.FromArgb(74,96,122);
    internal static Color Edge => Contrast ? SystemColors.WindowFrame : Color.FromArgb(113,149,194);
    internal static Color Paper => SystemColors.Window;
    internal static string LookupLabel=>L.LookupLabel;
    internal static string CancelLookupLabel=>L.CancelLookupLabel;
    internal static void LookupState(Button button,bool busy,Image icon,ToolTip hints)
    {
        button.Text=busy?CancelLookupLabel:LookupLabel;
        button.AccessibleName=button.Text;
        button.Image=icon;
        button.AccessibleDescription=busy?L.CancelLookupTip:
            L.LookupTip;
        hints.SetToolTip(button,button.AccessibleDescription);
    }
    internal static Color Wash => Contrast ? Paper : Color.FromArgb(242,247,253);
    internal static Color PanelColor => Contrast ? SystemColors.Control : Color.FromArgb(190,214,244);
    internal static readonly Font Body=new("Segoe UI",9.75f);
    internal static readonly Font Bold=new("Segoe UI",9.75f,FontStyle.Bold);
    internal static readonly Font Toolbar=new("Segoe UI",9.25f);
    internal static readonly Font Heading=new("Segoe UI",12.5f,FontStyle.Bold);

    internal static readonly ToolStripRenderer Renderer = Contrast ? new ToolStripSystemRenderer() :
        new ClassicRenderer(new Palette()){RoundedEdges=false};

    sealed class Palette:ProfessionalColorTable
    {
        public override Color ToolStripGradientBegin=>Color.FromArgb(250,253,255);
        public override Color ToolStripGradientMiddle=>Color.FromArgb(223,235,250);
        public override Color ToolStripGradientEnd=>Color.FromArgb(194,214,239);
        public override Color ToolStripBorder=>Edge;
        public override Color MenuStripGradientBegin=>Color.FromArgb(244,249,255);
        public override Color MenuStripGradientEnd=>Color.FromArgb(217,230,247);
        public override Color StatusStripGradientBegin=>ToolStripGradientBegin;
        public override Color StatusStripGradientEnd=>ToolStripGradientEnd;
        public override Color SeparatorDark=>Color.FromArgb(146,168,199);
        public override Color SeparatorLight=>Color.White;
        public override Color ButtonSelectedGradientBegin=>Color.FromArgb(255,246,201);
        public override Color ButtonSelectedGradientEnd=>Color.FromArgb(255,210,128);
        public override Color ButtonSelectedBorder=>Color.FromArgb(195,139,53);
    }
}

// Pane headings sit below the window title. Keep selection, keyboard focus
// and status colors on the rows, commands and record indicators themselves.
internal sealed class PaneHeader : Panel
{
    internal static readonly Font TitleFont=new("Segoe UI",11.25f,FontStyle.Bold);
    internal static Label Title(string text)=>new(){
        Text=text,UseMnemonic=false,Dock=DockStyle.Fill,AutoEllipsis=true,
        BackColor=Color.Transparent,ForeColor=Luna.Ink,Font=TitleFont,TextAlign=ContentAlignment.MiddleLeft
    };

    readonly bool secondary;
    internal PaneHeader(bool secondary=false)
    {
        this.secondary=secondary;
        Dock=DockStyle.Top;Height=32;Padding=new Padding(6,3,6,3);
        DoubleBuffered=true;ResizeRedraw=true;
        BackColor=SystemColors.Window;ForeColor=Luna.Ink;
    }
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        var r=ClientRectangle;
        if(Luna.Contrast||r.Width<2||r.Height<3){base.OnPaintBackground(e);return;}
        var top=secondary?Color.FromArgb(248,252,255):Color.FromArgb(232,242,255);
        var bottom=secondary?Color.FromArgb(218,233,251):Color.FromArgb(183,211,245);
        using var fill=new LinearGradientBrush(r,top,bottom,LinearGradientMode.Vertical);
        using var edge=new Pen(Luna.Edge);
        var g=e.Graphics;
        g.FillRectangle(fill,r);
        g.DrawLine(Pens.White,0,0,r.Right-1,0);
        g.DrawLine(edge,0,r.Bottom-1,r.Right-1,r.Bottom-1);
    }
}

internal sealed class ClassicRenderer(ProfessionalColorTable colors):ToolStripProfessionalRenderer(colors)
{
    // Native strip layout reserves slightly different margins for images and
    // text. Keep its widths, dropdown arrows, check margins and overflow logic.
    protected override void OnRenderItemImage(ToolStripItemImageRenderEventArgs e)
    {
        var rect=e.ImageRectangle;
        if(e.Image!=null && !e.Item.IsOnDropDown && e.Item.TextDirection==ToolStripTextDirection.Horizontal){
            rect.Y=Luna.CenterY(e.Item.ContentRectangle,rect.Height);
            base.OnRenderItemImage(new ToolStripItemImageRenderEventArgs(e.Graphics,e.Item,e.Image,rect));
        }else base.OnRenderItemImage(e);
    }
    protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
    {
        if(!e.Item.IsOnDropDown && e.TextDirection==ToolStripTextDirection.Horizontal){
            var rect=e.TextRectangle;
            rect.Y=Luna.CenterY(e.Item.ContentRectangle,rect.Height);
            e.TextRectangle=rect;
        }
        base.OnRenderItemText(e);
    }

    protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e)
    {
        if(e.ToolStrip is ToolStripDropDown or MenuStrip){base.OnRenderToolStripBackground(e);return;}
        var r=e.ToolStrip.ClientRectangle;
        Luna.Chrome(e.Graphics,r);
        e.Graphics.DrawLine(Pens.White,0,0,r.Width,0);
    }
}

// Keep native Button keyboard, default action and accessibility semantics.
internal class RaisedButton : Button
{
    bool over,down;
    internal Color? Tint=null;
    internal bool ShowDot=false;
    internal bool Quiet=false;
    internal RaisedButton(){UseMnemonic=false;DoubleBuffered=true;}
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);over=true;Invalidate();}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);over=false;down=false;Invalidate();}
    protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);down=true;Invalidate();}
    protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);down=false;Invalidate();}
    protected override void OnPaint(PaintEventArgs e)
    {
        if(Luna.Contrast){base.OnPaint(e);return;}
        var g=e.Graphics;var r=ClientRectangle;
        int Px(int n)=>LogicalToDeviceUnits(n);
        bool hot=Enabled&&(over||Focused);
        if(Enabled&&Quiet&&!hot&&Tint is Color highlight){
            Luna.Shine(g,r,Luna.Mix(Color.White,highlight,5),Luna.Mix(Color.White,highlight,14),
                Luna.Mix(Color.White,highlight,26),Luna.Mix(Color.White,highlight,10));
            Luna.Rim(g,r,Luna.Mix(highlight,Luna.Ink,20));
        }
        if(hot||!Quiet){
            Color rim;
            if(hot&&down){
                Luna.Shine(g,r,Color.FromArgb(242,173,77),Color.FromArgb(255,211,114),
                    Color.FromArgb(255,225,154),Color.FromArgb(255,239,186));
                rim=Color.FromArgb(158,91,14);
            }else if(hot){
                Luna.Chrome(g,r,true);
                rim=Color.FromArgb(199,124,15);
            }else if(Tint is Color c){
                Luna.Shine(g,r,Luna.Mix(Color.White,c,3),Luna.Mix(Color.White,c,13),
                    Luna.Mix(Color.White,c,23),Luna.Mix(Color.White,c,10));
                rim=Luna.Mix(Luna.Edge,c,55);
            }else{
                Luna.Shine(g,r,Color.White,Color.FromArgb(244,248,255),Color.FromArgb(216,230,249),Color.FromArgb(243,248,254));
                rim=Color.FromArgb(83,123,176);
            }
            Luna.Rim(g,r,Enabled?rim:SystemColors.ControlDark);
        }
        int w=Math.Min(Math.Max(0,Height-2),Image!=null?Px(16):ShowDot?Px(9):0);
        int tw=TextRenderer.MeasureText(g,Text,Font,Size.Empty,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix).Width;
        int x=Quiet&&Text.Length>0?Px(3):Math.Max(Px(3),(Width-tw-w-(w>0&&Text.Length>0?Px(5):0))/2);
        if(down&&over)x++;
        if(w>0){
            var rect=Luna.CenterIcon(r,x,w);
            if(Image!=null){
                if(Enabled)g.DrawImage(Image,rect);
                else if(Image.Size==rect.Size)ControlPaint.DrawImageDisabled(g,Image,x,rect.Top,BackColor);
                else{
                    using var scaled=new Bitmap(Image,rect.Size);
                    ControlPaint.DrawImageDisabled(g,scaled,x,rect.Top,BackColor);
                }
            }else Luna.Dot(g,rect,Tint??Luna.Blue);
            x+=w+Px(5);
        }
        if(Text.Length>0)TextRenderer.DrawText(g,Text,Font,new Rectangle(x,0,Math.Max(0,Width-x-Px(3)),Height),
            !Enabled?SystemColors.GrayText:Luna.Ink,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|
            TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter);
        if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,Rectangle.Inflate(r,-3,-3));
    }
}


// A textual status has the same meaning without the colored lamp.
internal sealed class RecordState : Label
{
    Color lamp;
    internal RecordState(){
        TextAlign=ContentAlignment.MiddleCenter;Font=Luna.Toolbar;UseMnemonic=false;
        Width=100;Dock=DockStyle.Right;AccessibleRole=AccessibleRole.StaticText;
        BackColor=Luna.Paper;ForeColor=Luna.Ink;
    }
    internal void Display(string text,Color color){
        if(lamp==color&&Text==text)return;
        lamp=color;Text=AccessibleName=text;
        Width=TextRenderer.MeasureText(text,Font).Width+LogicalToDeviceUnits(34);
        Invalidate();
    }
    protected override void OnPaint(PaintEventArgs e){
        if(Luna.Contrast){base.OnPaint(e);return;}
        var g=e.Graphics;
        var r=ClientRectangle;
        Luna.Shine(g,r,Color.White,Luna.Mix(Color.White,lamp,12),Luna.Mix(Color.White,lamp,25),Luna.Mix(Color.White,lamp,8));
        Luna.Rim(g,r,Luna.Mix(lamp,Color.Black,24));
        int size=LogicalToDeviceUnits(10);
        Luna.Dot(g,Luna.CenterIcon(r,LogicalToDeviceUnits(8),size),lamp);
        r.X+=LogicalToDeviceUnits(20);r.Width-=LogicalToDeviceUnits(24);
        TextRenderer.DrawText(g,Text,Font,r,Luna.Ink,TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|TextFormatFlags.SingleLine);
    }
}
