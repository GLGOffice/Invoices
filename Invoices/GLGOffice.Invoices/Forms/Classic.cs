using System.Drawing.Drawing2D;
using GLGOffice.Invoices.Presentation;

namespace GLGOffice.Invoices.Forms;

internal static class Classic
{
    internal static bool Contrast=>SystemInformation.HighContrast;
    internal static Color Ink=>Contrast?SystemColors.ControlText:Color.FromArgb(22,50,86);
    internal static Color Panel=>Contrast?SystemColors.Control:Color.FromArgb(199,219,244);
    internal static Color Wash=>Contrast?SystemColors.Window:Color.FromArgb(241,247,255);
    internal static Color Match=>Contrast?SystemColors.Window:Color.FromArgb(255,234,171);
    internal static Font Body {get;}=new("Segoe UI",9.25f);
    internal static Font Bold {get;}=new("Segoe UI",9.5f,FontStyle.Bold);
    internal static ToolStripRenderer Renderer {get;}=Contrast?new ToolStripSystemRenderer():new BlueRenderer();
    internal static void Surface(Graphics g,Rectangle rect,bool dark=false,bool hot=false){
        if(rect.Height<=1||rect.Width<=1)return;
        Color[] stops=hot?[Color.FromArgb(255,251,224),Color.FromArgb(255,229,155),Color.FromArgb(255,202,94),Color.FromArgb(255,231,151)]:
            dark?[Color.FromArgb(84,153,225),Color.FromArgb(49,112,193),Color.FromArgb(24,82,157),Color.FromArgb(39,107,187)]:
            [Color.White,Color.FromArgb(222,236,254),Color.FromArgb(202,223,250),Color.FromArgb(227,239,255)];
        using var brush=new LinearGradientBrush(rect,stops[0],stops[3],90f){
            InterpolationColors=new ColorBlend{Colors=stops,Positions=[0,.45f,.50f,1]}};
        g.FillRectangle(brush,rect);
        using var edge=new Pen(dark?Color.FromArgb(28,68,117):Color.FromArgb(134,167,206));
        g.DrawLine(edge,rect.Left,rect.Bottom-1,rect.Right,rect.Bottom-1);
    }
    internal static Label Title(string text)=>new(){Text=text,Dock=DockStyle.Fill,AutoEllipsis=true,
        BackColor=Color.Transparent,ForeColor=Contrast?SystemColors.ActiveCaptionText:Color.White,
        Font=Bold,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
    internal static Button Button(string text,string key,int width)=>new(){
        Text=text,Image=Icons.Get(key),TextImageRelation=TextImageRelation.ImageBeforeText,
        Width=width,Height=29,Font=Body,AccessibleName=text,UseVisualStyleBackColor=true};
    internal static void StyleGrid(DataGridView table){
        table.BackgroundColor=SystemColors.Window;
        table.BorderStyle=BorderStyle.FixedSingle;
        table.RowTemplate.Height=25;
        table.ColumnHeadersHeightSizeMode=DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        table.ColumnHeadersHeight=29;
        table.AlternatingRowsDefaultCellStyle.BackColor=Wash;
        if(Contrast)return;
        table.GridColor=Color.FromArgb(211,224,239);
        table.DefaultCellStyle.ForeColor=Ink;
        table.EnableHeadersVisualStyles=false;
        var style=table.ColumnHeadersDefaultCellStyle;
        style.ForeColor=style.SelectionForeColor=Ink;
        style.BackColor=style.SelectionBackColor=Color.FromArgb(215,232,254);
        table.CellPainting+=(_,e)=>{
            if(e.RowIndex!=-1||e.ColumnIndex<0||e.Graphics==null)return;
            Surface(e.Graphics,e.CellBounds);
            e.Paint(e.CellBounds,DataGridViewPaintParts.ContentForeground|DataGridViewPaintParts.Border);
            e.Handled=true;
        };
    }
    sealed class BlueRenderer:ToolStripProfessionalRenderer
    {
        internal BlueRenderer(){RoundedEdges=false;}
        protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e){
            if(e.ToolStrip is ToolStripDropDown or MenuStrip){base.OnRenderToolStripBackground(e);return;}
            Surface(e.Graphics,e.ToolStrip.ClientRectangle);
        }
        protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e){
            if((e.Item.Selected||e.Item.Pressed)&&e.Item.Enabled)Surface(e.Graphics,new Rectangle(Point.Empty,e.Item.Size),hot:true);
            else base.OnRenderButtonBackground(e);
        }
    }
}
internal sealed class InvoiceBand:Panel
{
    internal InvoiceBand(){
        Dock=DockStyle.Top;Height=35;DoubleBuffered=true;ResizeRedraw=true;BackColor=SystemColors.ActiveCaption;
        Padding=new Padding(7,3,6,4);
    }
    protected override void OnPaintBackground(PaintEventArgs e){
        if(Classic.Contrast)base.OnPaintBackground(e);
        else Classic.Surface(e.Graphics,ClientRectangle,true);
    }
}

partial class MainForm
{
    readonly Label caption=Classic.Title("");
    readonly Label modeBadge=new(){Dock=DockStyle.Left,TextAlign=ContentAlignment.MiddleCenter,Width=140,
        BorderStyle=BorderStyle.FixedSingle,Font=Classic.Body,UseMnemonic=false};
    readonly Button unlock=Classic.Button("რედაქტირება","Edit",145);
    readonly Button history=Classic.Button("ისტორია","History",113);
    readonly ToolStripStatusLabel warning=new(){IsLink=true,Image=Icons.Get("Items"),Visible=false};
    bool protectedInvoice;
    bool pending;
    string? activeFile;

    public void FocusNumber(){
        fields["Number"].Focus();
        fields["Number"].SelectAll();
    }
    void UpdateHeader(){
        caption.Text="   № "+(fields["Number"].Text.Length>0?fields["Number"].Text:"—")+
            "     •     "+date.Value.ToString("dd.MM.yyyy")+"     "+fields["CName"].Text;
        modeBadge.Text=protectedInvoice?"მხოლოდ კითხვა":pending?"შესანახია":activeFile==null?"ახალი":"შენახულია";
        modeBadge.ForeColor=Classic.Ink;
        modeBadge.BackColor=Classic.Contrast?SystemColors.Control:protectedInvoice?Classic.Wash:pending?Classic.Match:Color.FromArgb(210,243,215);
        history.Enabled=!string.IsNullOrWhiteSpace(fields["CName"].Text)||!string.IsNullOrWhiteSpace(fields["CTaxId"].Text);
        unlock.Visible=protectedInvoice;
    }
    void BuildChrome(ToolStripButton about)
    {
        Font=Classic.Body;
        workspace.BackColor=Classic.Contrast?SystemColors.AppWorkspace:Color.FromArgb(166,189,217);
        foreach(ToolStrip t in new ToolStrip[]{actions,bar,strip}){t.Renderer=Classic.Renderer;t.Font=Classic.Body;t.ForeColor=Classic.Ink;}
        bar.AccessibleName="ინვოისის ბრძანებები";
        actions.AccessibleName="პროდუქციის სტრიქონების ბრძანებები";
        strip.AccessibleName="ინვოისის მდგომარეობა";
        var menu=new MenuStrip{Font=Classic.Body,Renderer=Classic.Renderer};
        MainMenuStrip=menu;
        void MenuGroup(string title,params (Command c,string keys)[] entries){
            var group=new ToolStripMenuItem(title);
            menu.Items.Add(group);
            foreach(var (c,keys) in entries){
                var b=buttons[c];
                var item=new ToolStripMenuItem(b.Text,b.Image,(_,_)=>Requested(c)){ShortcutKeyDisplayString=keys};
                group.DropDownItems.Add(item);
                group.DropDownOpening+=(_,_)=>item.Enabled=b.Enabled&&(c!=Command.EditInvoice||protectedInvoice);
                if(keys!="")b.ToolTipText=b.Text+"  ("+keys+")";
            }
        }
        MenuGroup("ფაილი",(Command.New,"Ctrl+N"),(Command.Open,"Ctrl+O"),(Command.Save,"Ctrl+S"),
            (Command.SaveAs,"Ctrl+Shift+S"),(Command.Pdf,"Ctrl+E"),(Command.Preview,"Ctrl+F2"),(Command.Print,"Ctrl+P"));
        MenuGroup("ინვოისი",(Command.Register,"F8"),(Command.CustomerHistory,"Ctrl+H"),(Command.EditInvoice,""),
            (Command.Clients,"F3"),(Command.Prices,"F4"),(Command.Profile,""));
        var invoiceMenu=(ToolStripMenuItem)menu.Items[1];
        var lookupItem=new ToolStripMenuItem(LookupLabel,lookupIcon,(_,_)=>rs.PerformClick()){ShortcutKeyDisplayString="Alt+R"};
        invoiceMenu.DropDownItems.Insert(4,lookupItem);
        invoiceMenu.DropDownOpening+=(_,_)=>{
            lookupItem.Enabled=rs.Enabled;
            lookupItem.Text=rs.Text;
            lookupItem.Image=rs.Image;
        };
        MenuGroup("პროდუქცია",(Command.Pick,"F2"),(Command.Add,"Ctrl+Ins"),(Command.DuplicateRows,"Ctrl+D"),
            (Command.Top,""),(Command.Up,"Alt+↑"),(Command.Down,"Alt+↓"),(Command.Bottom,""),(Command.Delete,"Del"));
        MenuGroup("მონაცემები",(Command.Cloud,""),(Command.Source,""),(Command.Refresh,""),(Command.Folder,""));
        menu.Items.Add(new ToolStripMenuItem("ინფორმაცია",about.Image,(_,_)=>about.PerformClick()){Alignment=ToolStripItemAlignment.Right});
        var band=new InvoiceBand();
        history.Dock=unlock.Dock=DockStyle.Right;
        history.Click+=(_,_)=>Requested(Command.CustomerHistory);
        unlock.Click+=(_,_)=>Requested(Command.EditInvoice);
        hints.SetToolTip(history,"ამ კლიენტის ინვოისები  (Ctrl+H)");
        band.Controls.AddRange([caption,modeBadge,unlock,new Panel{Dock=DockStyle.Right,Width=5,BackColor=Color.Transparent},history]);
        Controls.Add(menu);Controls.Add(band);
        Controls.SetChildIndex(band,1);
        workspace.BringToFront();
        foreach(string key in new[]{"Number","CName","CTaxId"})fields[key].TextChanged+=(_,_)=>UpdateHeader();
        date.ValueChanged+=(_,_)=>UpdateHeader();
        strip.Items.Insert(1,warning);
        warning.Click+=(_,_)=>{
            var row=grid.Rows.Cast<DataGridViewRow>().FirstOrDefault(r=>r.ErrorText.Length>0);
            if(row==null)return;
            grid.CurrentCell=row.Cells[3];grid.Focus();
            MessageBox.Show(this,row.ErrorText,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
        };
        foreach(var item in new[]{sourceStatus,rowStatus,amountStatus,warning}){
            item.BorderSides=ToolStripStatusLabelBorderSides.Left;
            item.BorderStyle=Border3DStyle.SunkenOuter;
            item.Padding=new Padding(4,1,4,1);
        }
        amountStatus.Font=Classic.Bold;
        UpdateHeader();
    }
}
