using GLGOffice.Invoices.Presentation;

namespace GLGOffice.Invoices.Forms;

internal static class Classic
{
    internal static bool Contrast=>Luna.Contrast;
    internal static Color Ink=>Luna.Ink;
    internal static Color Panel=>Luna.PanelColor;
    internal static Color Wash=>Luna.Wash;
    internal static Color Match=>Contrast?SystemColors.Window:Color.FromArgb(255,234,171);
    internal static Font Body=>Luna.Toolbar;
    internal static Font Bold=>Luna.Bold;
    internal static ToolStripRenderer Renderer=>Luna.Renderer;
    internal static readonly Icon AppIcon=CreateIcon();
    static Icon CreateIcon()
    {
        using var image=Icons.Get("Items");
        using var png=new MemoryStream();
        image.Save(png,System.Drawing.Imaging.ImageFormat.Png);
        using var bytes=new MemoryStream();
        using var writer=new BinaryWriter(bytes);
        writer.Write((short)0);writer.Write((short)1);writer.Write((short)1);
        writer.Write((byte)image.Width);writer.Write((byte)image.Height);writer.Write((short)0);
        writer.Write((short)1);writer.Write((short)32);
        writer.Write((int)png.Length);writer.Write(22);
        png.WriteTo(bytes);bytes.Position=0;
        using var icon=new Icon(bytes);
        return (Icon)icon.Clone();
    }
    internal static PictureBox Symbol(string key)=>new(){Image=Icons.Get(key),Width=26,Dock=DockStyle.Left,
        BackColor=Color.Transparent,SizeMode=PictureBoxSizeMode.CenterImage};
    internal static Label Title(string text)=>new(){Text=text,Dock=DockStyle.Fill,AutoEllipsis=true,
        BackColor=Color.Transparent,ForeColor=Contrast?SystemColors.ActiveCaptionText:Color.White,
        Font=Luna.Heading,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};
    internal static Button Button(string text,string key,int width)=>new RaisedButton{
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
            Luna.Chrome(e.Graphics,e.CellBounds);
            e.Paint(e.CellBounds,DataGridViewPaintParts.ContentForeground|DataGridViewPaintParts.Border);
            e.Handled=true;
        };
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
        else Luna.Band(e.Graphics,ClientRectangle);
    }
}

partial class MainForm
{
    readonly Label caption=Classic.Title("");
    readonly RecordState modeBadge=new();
    readonly Panel unlockGap=new(){Dock=DockStyle.Right,Width=6,BackColor=Color.Transparent};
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
        caption.Text="№ "+(fields["Number"].Text.Length>0?fields["Number"].Text:"—")+
            "     •     "+date.Value.ToString("dd.MM.yyyy")+"     "+fields["CName"].Text;
        if(protectedInvoice)modeBadge.Display("მხოლოდ კითხვა",Luna.Slate);
        else if(pending)modeBadge.Display("შესანახია",Luna.Amber);
        else if(activeFile==null)modeBadge.Display("ახალი",Luna.Blue);
        else modeBadge.Display("შენახულია",Luna.Green);
        hints.SetToolTip(caption,caption.Text);
        history.Enabled=!string.IsNullOrWhiteSpace(fields["CName"].Text)||!string.IsNullOrWhiteSpace(fields["CTaxId"].Text);
        unlockGap.Visible=unlock.Visible=protectedInvoice;
    }
    void BuildChrome(ToolStripMenuItem about)
    {
        Font=Classic.Body;
        Icon=Classic.AppIcon;
        fileStatus.ImageAlign=ContentAlignment.MiddleLeft;
        fileStatus.Padding=new Padding(6,2,4,2);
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
                group.DropDownOpening+=(_,_)=>item.Enabled=b.Enabled&&(c!=Command.EditInvoice||protectedInvoice)&&(c!=Command.CustomerHistory||history.Enabled);
                if(keys!="")b.ToolTipText=b.Text+"  ("+keys+")";
            }
        }
        MenuGroup("ფაილი",(Command.New,"Ctrl+N"),(Command.Open,"Ctrl+O"),(Command.Save,"Ctrl+S"),
            (Command.SaveAs,"Ctrl+Shift+S"),(Command.Pdf,"Ctrl+E"),(Command.Preview,"Ctrl+F2"),(Command.Print,"Ctrl+P"));
        MenuGroup("ინვოისი",(Command.Register,"F8"),(Command.CustomerHistory,"Ctrl+H"),(Command.EditInvoice,""),
            (Command.Clients,"F3"),(Command.Prices,"F4"),(Command.Profile,""));
        var invoiceMenu=(ToolStripMenuItem)menu.Items[1];
        var lookupItem=new ToolStripMenuItem(LookupLabel,lookupIcon,(_,_)=>ActivateLookup()){ShortcutKeyDisplayString="Alt+R"};
        invoiceMenu.DropDownItems.Insert(4,lookupItem);
        invoiceMenu.DropDownOpening+=(_,_)=>{
            lookupItem.Enabled=rs.Enabled;
            lookupItem.Text=rs.Text;
            lookupItem.Image=rs.Image;
        };
        MenuGroup("პროდუქცია",(Command.Pick,"F2"),(Command.Add,"Ctrl+Ins"),(Command.DuplicateRows,"Ctrl+D"),
            (Command.Top,""),(Command.Up,"Alt+↑"),(Command.Down,"Alt+↓"),(Command.Bottom,""),(Command.Delete,"Del"));
        MenuGroup("მონაცემები",(Command.Cloud,""),(Command.Source,""),(Command.Refresh,""),(Command.Folder,""));
        var help=new ToolStripMenuItem("დახმარება",Icons.Get("History")){Alignment=ToolStripItemAlignment.Right};
        help.DropDownItems.Add(new ToolStripMenuItem("კლავიატურის მალსახმობები",Icons.Get("Items"),
            (_,_)=>{using var guide=new KeyboardGuide();guide.ShowDialog(this);}){ShortcutKeys=Keys.F1});
        help.DropDownItems.Add(new ToolStripSeparator());
        help.DropDownItems.Add(about);
        menu.Items.Add(help);
        var band=new InvoiceBand();
        history.Dock=unlock.Dock=DockStyle.Right;
        history.Click+=(_,_)=>Requested(Command.CustomerHistory);
        unlock.Click+=(_,_)=>Requested(Command.EditInvoice);
        hints.SetToolTip(history,"ამ კლიენტის ინვოისები  (Ctrl+H)");
        caption.SizeChanged+=(_,_)=>caption.Font=caption.Width<LogicalToDeviceUnits(460)?Classic.Bold:Luna.Heading;
        band.Controls.AddRange([caption,Classic.Symbol("File"),modeBadge,
            new Panel{Dock=DockStyle.Right,Width=6,BackColor=Color.Transparent},unlock,unlockGap,history]);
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
