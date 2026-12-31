using GLGOffice.Invoices.Services;

namespace GLGOffice.Invoices.Forms;

// A row selects the complete invoice or record. The lower pane explains the
// differences without offering unsafe field-level merges of linked data.
internal sealed partial class SyncConflictDialog : Form
{
    const int MaxRows=6;
    int pageSize;
    int[] heights=[];
    readonly FlowLayoutPanel nav=new(){Dock=DockStyle.Right,WrapContents=false,Width=144};
    readonly Panel detailsPanel;
    readonly Panel body=new(){Dock=DockStyle.Fill,Padding=new Padding(8,0,8,7),TabIndex=0};
    static string T(string en,string ka)=>L.English?en:ka;
    static string LocalLabel=>T("Local","ლოკალური");
    static string RemoteLabel=>T("Remote","დისტანციური");
    static string Title(SyncChoice choice)=>choice switch {
        SyncChoice.Local=>T("Use local",LocalLabel),
        SyncChoice.Skip=>T("Skip","გამოტოვება"),
        SyncChoice.Drive=>T("Use remote",RemoteLabel),
        _=>throw new ArgumentOutOfRangeException(nameof(choice))
    };
    static string IconKey(SyncChoice choice)=>choice switch {
        SyncChoice.Local=>"KeepLocal", SyncChoice.Skip=>"Skip", SyncChoice.Drive=>"UseDrive",
        _=>throw new ArgumentOutOfRangeException(nameof(choice))
    };
    static string Description(SyncChoice choice)=>choice switch {
        SyncChoice.Local=>T("Replace the remote copy with this local version","დისტანციური ასლის შეცვლა ლოკალური ვერსიით"),
        SyncChoice.Skip=>T("Leave both copies and review again next sync","ორივე ასლის დატოვება შემდეგ სინქრონიზაციამდე"),
        _=>T("Replace the local copy with this remote version","ლოკალური ასლის შეცვლა დისტანციური ვერსიით")
    };
    static string KindName(SyncKind kind)=>kind switch {
        SyncKind.Invoice=>L.Invoice, SyncKind.Client=>L.Client, SyncKind.Category=>T("Category","კატეგორია"),
        _=>T("Price","ფასი")
    };

    readonly IReadOnlyList<SyncConflict> conflicts;
    readonly Dictionary<SyncConflict,SyncChoice> choices=[];
    readonly Dictionary<string,Image> images=[];
    readonly ToolTip hints=new();
    readonly Label count=new(){Dock=DockStyle.Right,Width=370,TextAlign=ContentAlignment.MiddleRight,
        BackColor=Color.Transparent,Font=Luna.Toolbar};
    readonly Label instructions=new(){Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,
        Text=T("Choose a whole invoice or record. Unresolved rows return at the next sync.",
            "აირჩიეთ სრული ვერსია. გადადებულ ჩანაწერებს შემდეგ ჯერზე ისევ ნახავთ.")};
    readonly Panel viewport=new(){Dock=DockStyle.Fill,AutoScroll=true,Margin=Padding.Empty};
    readonly Label pageLabel=new(){Width=72,TextAlign=ContentAlignment.MiddleCenter,Height=27,Margin=Padding.Empty};
    readonly List<Label> captions=[];
    readonly Func<string,bool> confirm;
    readonly Panel footer=new(){Dock=DockStyle.Bottom,Height=45,BackColor=Luna.PanelColor,TabIndex=3};
    int page,active=-1;
    internal readonly List<ComparisonActions<SyncChoice>> Rows=[];
    internal readonly Dictionary<SyncChoice,RaisedButton> Bulk=[];
    internal readonly RaisedButton Apply,Next,Previous;
    internal IReadOnlyDictionary<SyncConflict,SyncChoice> Choices=>choices;

    internal static IReadOnlyDictionary<SyncConflict,SyncChoice>? Review(IWin32Window owner,string folder,
        IReadOnlyList<SyncConflict> conflicts)
    {
        using var dialog=new SyncConflictDialog(folder,conflicts);
        return dialog.ShowDialog(owner)==DialogResult.OK ? dialog.Choices : null;
    }

    Image Picture(string name)
    {
        if(!images.TryGetValue(name,out var image)) images.Add(name,image=Icons.Get(name));
        return image;
    }

    RaisedButton ButtonFor(string title,string icon,int width)=>new(){
        Text=title,AccessibleName=title,Width=width,Height=29,Image=Picture(icon),Font=Luna.Toolbar,
        TextImageRelation=TextImageRelation.ImageBeforeText,Margin=new Padding(2,0,2,0)
    };

    internal SyncConflictDialog(string folder,IReadOnlyList<SyncConflict> conflicts,Func<string,bool>? confirm=null)
    {
        if(conflicts.Count==0) throw new ArgumentException(nameof(conflicts));
        this.conflicts=conflicts;
        this.confirm=confirm??(message=>MessageBox.Show(this,message,Text,MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)==DialogResult.Yes);
        Text=T("Resolve sync conflicts","სინქრონიზაციის კონფლიქტები");
        Icon=Classic.AppIcon;
        StartPosition=FormStartPosition.CenterParent;
        MinimizeBox=ShowInTaskbar=false;
        AutoScaleDimensions=new SizeF(96,96);
        AutoScaleMode=AutoScaleMode.Dpi;
        Font=Luna.Body;
        ForeColor=Luna.Ink;
        BackColor=Luna.Wash;
        int tallest=conflicts.Chunk(MaxRows).Max(group=>group.Sum(c=>c.Kind==SyncKind.Invoice?48:37));
        ClientSize=new Size(994,305+tallest);
        MinimumSize=new Size(792,Math.Min(480,Height));

        var header=new PaneHeader();
        var title=PaneHeader.Title(folder);
        hints.SetToolTip(title,folder);
        header.Controls.AddRange([title,Symbol("Sync"),count]);
        var info=new Panel{Dock=DockStyle.Top,Height=34,Padding=new Padding(9,3,8,2),TabIndex=1};
        Previous=ButtonFor("","Up",32);
        Next=ButtonFor("","Down",32);
        Previous.AccessibleName=T("Previous page","წინა გვერდი");
        Next.AccessibleName=T("Next page","შემდეგი გვერდი");
        hints.SetToolTip(Previous,Previous.AccessibleName+"  Ctrl+PgUp");
        hints.SetToolTip(Next,Next.AccessibleName+"  Ctrl+PgDn");
        Previous.Click+=(_,_)=>ChangePage(page-1);
        Next.Click+=(_,_)=>ChangePage(page+1);
        nav.Controls.AddRange([Previous,pageLabel,Next]);
        info.Controls.AddRange([instructions,nav]);
        hints.SetToolTip(instructions,instructions.Text);

        var left=new FlowLayoutPanel{Dock=DockStyle.Left,Padding=new Padding(4,8,0,0),Width=500,
            WrapContents=false,TabIndex=0};
        var label=new Label{Text=T("All rows","ყველა რიგი"),
            Font=Luna.Toolbar,Width=110,Height=29,TextAlign=ContentAlignment.MiddleCenter,Margin=Padding.Empty};
        left.Controls.Add(label);
        foreach(var choice in Enum.GetValues<SyncChoice>()) {
            var b=ButtonFor(Title(choice),IconKey(choice),choice==SyncChoice.Drive?134:118);
            b.Tint=ComparisonActions<SyncChoice>.Tint(Bulk.Count);
            b.AccessibleName=label.Text+" • "+b.Text;
            b.AccessibleDescription=Description(choice)+T(" • All pages"," • ყველა გვერდი");
            hints.SetToolTip(b,b.AccessibleName+Environment.NewLine+b.AccessibleDescription);
            b.Click+=(_,_)=>{
                foreach(var conflict in conflicts) choices[conflict]=choice;
                foreach(var row in Rows) row.Preview(choice);
                RefreshSummary();
                ShowDetails();
            };
            Bulk.Add(choice,b);
            left.Controls.Add(b);
        }
        Apply=ButtonFor(T("Confirm","დადასტურება"),"OK",134);
        Apply.Click+=(_,_)=>AcceptChoices();
        var close=ButtonFor(L.Cancel,"Cancel",114);
        close.DialogResult=DialogResult.Cancel;
        CancelButton=close;
        var right=new FlowLayoutPanel{Dock=DockStyle.Right,Width=262,Padding=new Padding(0,8,0,0),
            WrapContents=false,TabIndex=1};
        right.Controls.AddRange([Apply,close]);
        footer.Controls.AddRange([left,right]);

        detailsPanel=CreateDetails();
        body.Controls.AddRange([viewport,detailsPanel]);
        Controls.AddRange([body,info,header,footer]);
        Load+=(_,_)=>{
            MeasurePages();
            body.SizeChanged+=(_,_)=>FitPage();
            DpiChanged+=(_,_)=>BeginInvoke(MeasurePages);
        };
        Shown+=(_,_)=>FocusRow(0);
    }

    PictureBox Symbol(string key)=>new(){Image=Picture(key),Width=28,Dock=DockStyle.Left,
        SizeMode=PictureBoxSizeMode.CenterImage,BackColor=Color.Transparent};

    int RowHeight(SyncConflict row)=>LogicalToDeviceUnits(row.Kind==SyncKind.Invoice?47:36);

    // Keep the column headers and focused row fully visible. On a short window
    // page through fewer complete rows instead of clipping a partially visible one.
    void MeasurePages()
    {
        heights=Enumerable.Range(1,Math.Min(MaxRows,conflicts.Count)).Select(n=>
            LogicalToDeviceUnits(27)+2+conflicts.Chunk(n).Max(group=>group.Sum(RowHeight)+group.Length)).ToArray();
        pageSize=0;
        FitPage();
    }

    void FitPage()
    {
        int room=body.DisplayRectangle.Height;
        int capacity=Math.Max(1,Array.FindLastIndex(heights,h=>h<=room-LogicalToDeviceUnits(151))+1);
        if(capacity==pageSize) {
            SizeDetails();
            return;
        }
        pageSize=capacity;
        int keep=Math.Max(0,active);
        ChangePage(keep/pageSize,keep);
    }

    void SizeDetails()
    {
        if(viewport.Controls.Count==0) return;
        detailsPanel.Height=Math.Max(LogicalToDeviceUnits(115),
            body.DisplayRectangle.Height-viewport.Controls[0].Height);
    }

    void FocusRow(int index)
    {
        var first=Rows[index];
        if(first.Undo.Visible) first.Undo.Focus();
        else first.Commands[SyncChoice.Local].Focus();
    }

    void ChangePage(int index,int? keep=null)
    {
        if(index<0 || index*pageSize>=conflicts.Count) return;
        bool focus=keep==null||viewport.ContainsFocus;
        page=index;
        nav.Visible=conflicts.Count>pageSize;
        Previous.Enabled=page>0;
        Next.Enabled=(page+1)*pageSize<conflicts.Count;
        pageLabel.Text=$"{page+1} / {(conflicts.Count+pageSize-1)/pageSize}";
        viewport.SuspendLayout();
        viewport.AutoScrollPosition=Point.Empty;
        while(viewport.Controls.Count>0) viewport.Controls[0].Dispose();
        Rows.Clear();
        captions.Clear();
        int start=page*pageSize;
        int n=Math.Min(pageSize,conflicts.Count-start);
        int Px(int size)=>LogicalToDeviceUnits(size);
        var table=new TableLayoutPanel {Dock=DockStyle.Top,Margin=Padding.Empty,BackColor=Luna.Edge,
            CellBorderStyle=TableLayoutPanelCellBorderStyle.Single,ColumnCount=4,RowCount=n+1};
        table.SuspendLayout();
        table.ColumnStyles.Add(new(SizeType.Absolute,Px(210)));
        table.ColumnStyles.Add(new(SizeType.Percent,50));
        table.ColumnStyles.Add(new(SizeType.Absolute,Px(132)));
        table.ColumnStyles.Add(new(SizeType.Percent,50));
        table.RowStyles.Add(new(SizeType.Absolute,Px(27)));
        int height=Px(27)+n+2;
        string local=LocalLabel;
        string[] names=[T("Invoice / record","ინვოისი / ჩანაწერი"),local,L.Action,RemoteLabel];
        for(int c=0;c<4;c++) table.Controls.Add(new Label{Text=names[c],Dock=DockStyle.Fill,Margin=Padding.Empty,
            Padding=new Padding(Px(7),0,Px(7),0),BackColor=Luna.PanelColor,Font=Luna.Bold,
            TextAlign=c==2?ContentAlignment.MiddleCenter:ContentAlignment.MiddleLeft},c,0);

        for(int i=0;i<n;i++) {
            int row=i, number=start+i;
            var item=conflicts[number];
            var color=i%2==0?Luna.Paper:Luna.Wash;
            int h=RowHeight(item);
            table.RowStyles.Add(new(SizeType.Absolute,h));
            height+=h;
            string caption=KindName(item.Kind)+" • "+item.Name;
            var name=new Label{Text=item.Name.Replace("   •   ","\n"),UseMnemonic=false,AccessibleName=caption,Dock=DockStyle.Fill,
                AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,BackColor=color,Margin=Padding.Empty,
                Padding=new Padding(Px(30),0,Px(4),0),Cursor=Cursors.Hand};
            var glyph=Symbol(item.Kind switch { SyncKind.Invoice=>"Invoice",SyncKind.Price=>"Bank",
                SyncKind.Client=>"Client",_=>"Category" });
            glyph.Dock=DockStyle.None;
            void Align()=>glyph.SetBounds(0,0,name.Padding.Left,name.Height);
            name.Resize+=(_,_)=>Align();
            name.Controls.Add(glyph);
            Align();
            hints.SetToolTip(name,caption);
            hints.SetToolTip(glyph,caption);
            captions.Add(name);
            table.Controls.Add(name,0,i+1);
            ComparisonValue Cell(string value,string source,int col)
            {
                var cell=new ComparisonValue{Text=value,UseMnemonic=false,AccessibleName=source+" • "+value,
                    Margin=Padding.Empty,Dock=DockStyle.Fill,AutoEllipsis=true,BackColor=color,Cursor=Cursors.Hand,
                    Padding=new Padding(Px(6),0,Px(6),0),TextAlign=ContentAlignment.MiddleLeft};
                hints.SetToolTip(cell,value);
                table.Controls.Add(cell,col,row+1);
                return cell;
            }
            string Summary(bool drive)
            {
                if(item.Local==item.Drive && item.Differences.FirstOrDefault() is {} field)
                    return Field(field.Field)+"   •   "+((drive?field.Drive:field.Local)??"—");
                return drive?item.Drive:item.Local;
            }
            var left=Cell(Summary(false),local,1);
            var right=Cell(Summary(true),RemoteLabel,3);
            var commands=new ComparisonActions<SyncChoice>(caption,left,right,Enum.GetValues<SyncChoice>()
                .Select(c=>new ComparisonOption<SyncChoice>(c,Title(c),Description(c),Picture(IconKey(c)))).ToArray(),
                Picture("Undo"),hints){TabIndex=i};
            Rows.Add(commands);
            foreach(Control part in new Control[]{name,glyph,left,right})
                part.Click+=(_,_)=>{
                    // Do not leave Space bound to another row after a mouse selection.
                    if(!commands.ContainsFocus) FocusRow(row);
                };
            commands.Activated+=()=>SelectRow(number);
            commands.Chosen+=choice=>{
                var prior=Choice(item);
                if(choice is {} selected) choices[item]=selected;
                else choices.Remove(item);
                commands.Preview(choice,true,prior);
                RefreshSummary();
                SelectRow(number);
            };
            table.Controls.Add(commands,2,i+1);
            commands.Preview(Choice(item));
        }
        table.Height=height;
        table.ResumeLayout();
        viewport.Controls.Add(table);
        SizeDetails();
        viewport.ResumeLayout(true);
        RefreshSummary();
        int selected=keep??start;
        SelectRow(selected);
        if(Visible&&focus) FocusRow(selected-start);
    }

    SyncChoice? Choice(SyncConflict item)=>choices.TryGetValue(item,out var choice)?choice:null;

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if(keyData==(Keys.Control|Keys.PageDown)){Next.PerformClick();return true;}
        if(keyData==(Keys.Control|Keys.PageUp)){Previous.PerformClick();return true;}
        return base.ProcessCmdKey(ref msg,keyData);
    }

    int Count(SyncChoice choice)=>choices.Values.Count(v=>v==choice);
    void RefreshSummary()
    {
        int up=Count(SyncChoice.Local),down=Count(SyncChoice.Drive);
        count.Text=T($"Reviewed  {choices.Count} / {conflicts.Count}     •     Upload  {up}     •     Download  {down}",
            $"განხილული  {choices.Count} / {conflicts.Count}    •    ატვირთვა  {up}    •    ჩამოტვირთვა  {down}");
        count.Width=TextRenderer.MeasureText(count.Text,count.Font,Size.Empty,
            TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix).Width+LogicalToDeviceUnits(12);
        Apply.Enabled=choices.Count>0;
    }

    void AcceptChoices()
    {
        int up=Count(SyncChoice.Local),down=Count(SyncChoice.Drive);
        int pending=conflicts.Count-up-down;
        if(up+down>0&&!confirm(T(
            $"Replace entire invoices or records?\n\nRemote copies to replace    {up}\nLocal copies to replace    {down}\nLeave unresolved    {pending}\n\nBoth originals will be backed up locally.",
            $"შეიცვალოს სრული ინვოისები ან ჩანაწერები?\n\nდისტანციური ასლები შესაცვლელად    {up}\nლოკალური ასლები შესაცვლელად    {down}\nგადადებულია    {pending}\n\nორივე საწყისი ვერსია შეინახება ამ კომპიუტერზე."))) return;
        DialogResult=DialogResult.OK;
    }

    protected override void Dispose(bool disposing)
    {
        if(disposing) {
            hints.Dispose();
            foreach(var image in images.Values) image.Dispose();
            images.Clear();
        }
        base.Dispose(disposing);
    }
}
