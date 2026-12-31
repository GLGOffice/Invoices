using GLGOffice.Invoices.Presentation;
using GLGOffice.Invoices.Services;

namespace GLGOffice.Invoices.Forms;

partial class MainForm
{
    public RegisterPick? Browse(RegisterPresenter presenter)
    {
        using var dialog=new RegisterForm(presenter);
        return dialog.ShowDialog(this)==DialogResult.OK?dialog.Picked:null;
    }
}

internal sealed class RegisterForm : Form
{
    readonly RegisterPresenter model;
    readonly CancellationTokenSource cancelLoad=new();
    readonly Label heading=PaneHeader.Title(L.InvoiceRegister);
    readonly Label details=PaneHeader.Title("");
    readonly Label amount=PaneHeader.Title("");
    internal readonly TextBox Search=new(){Dock=DockStyle.Fill,PlaceholderText=L.NumberClientVATIDSKUOrProduct,AccessibleName=L.FindInvoice};
    internal readonly CheckBox Mine=new(){Text=L.ThisClient,Dock=DockStyle.Left,Width=128,AutoEllipsis=true};
    internal readonly DateTimePicker From=Calendar(L.StartDate),Until=Calendar(L.EndDate);
    internal readonly DataGridView Results=Table(L.Invoices),Lines=Table(L.InvoiceItems);
    readonly Button open=Classic.Button(L.Open,"Locked",118);
    readonly Button copy=Classic.Button(L.NewFromCopy,"DuplicateRows",146);
    readonly Button reset=Classic.Button(L.Clear,"Cancel",133);
    readonly ToolStripStatusLabel total=new(){Image=Icons.Get("Bank")};
    readonly ToolStripStatusLabel count=new(){Image=Icons.Get("Register")};
    readonly ToolStripStatusLabel file=new(){Spring=true,ImageAlign=ContentAlignment.MiddleLeft,Padding=new Padding(6,2,4,2),TextAlign=ContentAlignment.MiddleLeft,Image=Icons.Get("File")};
    readonly ToolStripStatusLabel skipped=new(){IsLink=true,Visible=false};
    readonly Label empty=new(){Dock=DockStyle.Fill,Text=L.Loading,TextAlign=ContentAlignment.MiddleCenter,Font=Classic.Bold,
        ForeColor=Classic.Ink,BackColor=SystemColors.Window};
    readonly ToolTip tips=new();
    ArchiveResult data=new([],[]);
    bool binding,loaded,reverse=true;
    int sort;
    internal RegisterPick? Picked{get;private set;}
    internal ArchivedInvoice? Selected=>Results.CurrentRow?.Tag as ArchivedInvoice;
    internal bool Ready=>loaded;
    static DateTimePicker Calendar(string label)=>new(){
        Dock=DockStyle.Left,Format=DateTimePickerFormat.Custom,CustomFormat="dd.MM.yyyy",ShowCheckBox=true,
        Width=145,Checked=false,AccessibleName=label};
    static DataGridView Table(string label){
        var table=new DataGridView{ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,
            AllowUserToResizeRows=false,Dock=DockStyle.Fill,RowHeadersVisible=false,MultiSelect=false,
            SelectionMode=DataGridViewSelectionMode.FullRowSelect,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,
            AccessibleName=label,ClipboardCopyMode=DataGridViewClipboardCopyMode.EnableWithoutHeaderText};
        Classic.StyleGrid(table);
        return table;
    }
    static void Columns(DataGridView grid,string[] titles,int[] widths,int firstNumeric,bool clickable){
        for(int i=0;i<titles.Length;i++){
            var column=new DataGridViewTextBoxColumn{HeaderText=titles[i],FillWeight=widths[i],
                SortMode=clickable?DataGridViewColumnSortMode.Programmatic:DataGridViewColumnSortMode.NotSortable};
            if(i>=firstNumeric)column.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
            column.DefaultCellStyle.Padding=new Padding(4,0,4,0);
            grid.Columns.Add(column);
        }
    }
    internal RegisterForm(RegisterPresenter presenter)
    {
        Icon=Classic.AppIcon;model=presenter;Text=L.GLGOfficeInvoiceRegister;StartPosition=FormStartPosition.CenterParent;
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        Font=Classic.Body;ClientSize=new Size(940,617);MinimumSize=new Size(754,531);
        BackColor=Classic.Panel;ShowInTaskbar=false;MinimizeBox=false;
        var controls=new Panel{Dock=DockStyle.Top,Height=77,Padding=new Padding(8,6,8,6),BackColor=Classic.Wash};
        var searchRow=new Panel{Dock=DockStyle.Top,Height=29};
        var searchPanel=new Panel{Dock=DockStyle.Fill,Padding=new Padding(4,2,6,1)};
        searchPanel.Controls.Add(Search);
        reset.Dock=DockStyle.Right;
        searchRow.Controls.AddRange([searchPanel,reset,new Label{Text=L.Find,Dock=DockStyle.Left,Width=74,
            Image=Icons.Get("Find"),ImageAlign=ContentAlignment.MiddleLeft,TextAlign=ContentAlignment.MiddleRight}]);
        var options=new Panel{Dock=DockStyle.Bottom,Height=27};
        Mine.Enabled=model.HasClient;Mine.Checked=model.History;
        tips.SetToolTip(Mine,model.HasClient?model.ClientName:L.ChooseAClientFirst);
        From.Value=new DateTime(DateTime.Today.Year,1,1);From.Checked=false;Until.Checked=false;
        Label DateLabel(string text,int width)=>new(){Text=text,Width=width,TextAlign=ContentAlignment.MiddleCenter,Dock=DockStyle.Left};
        var prev=Classic.Button(L.Previous,"Up",88);
        var next=Classic.Button(L.Next,"Down",100);
        prev.Dock=next.Dock=DockStyle.Right;
        prev.Click+=(_,_)=>MoveBy(-1);
        next.Click+=(_,_)=>MoveBy(1);
        options.Controls.AddRange([prev,new Panel{Width=4,Dock=DockStyle.Right},next,Until,DateLabel("—",23),From,DateLabel(L.Period,80),Mine]);
        searchRow.TabIndex=0;options.TabIndex=1;
        Mine.TabIndex=0;From.TabIndex=1;Until.TabIndex=2;prev.TabIndex=3;next.TabIndex=4;
        controls.Controls.AddRange([options,searchRow]);
        var title=new PaneHeader();
        title.Controls.AddRange([heading,new PictureBox{Image=Icons.Get("Register"),Dock=DockStyle.Left,Width=27,
            BackColor=Color.Transparent,SizeMode=PictureBoxSizeMode.CenterImage}]);
        var split=new SplitContainer{Width=940,Height=450,Orientation=Orientation.Horizontal,SplitterDistance=242,
            SplitterWidth=5,Panel1MinSize=92,Panel2MinSize=116,Dock=DockStyle.Fill};
        Columns(Results,[L.Date,L.InvoiceKey,L.Client,L.VATID,L.Row,L.Total],[15,12,30,15,13,15],4,true);
        Columns(Lines,[L.Sku,L.Description,L.Unit,L.Quantity,L.Price,L.AmountLabel],[15,30,13,15,13,14],3,false);
        split.Panel1.Controls.AddRange([Results,empty]);
        var preview=new PaneHeader(secondary:true);
        amount.Dock=DockStyle.Right;amount.Width=175;amount.TextAlign=ContentAlignment.MiddleRight;
        preview.Controls.AddRange([details,Classic.Symbol("Items"),amount]);
        split.Panel2.Controls.AddRange([Lines,preview]);
        var actions=new Panel{Dock=DockStyle.Bottom,Height=44,Padding=new Padding(7,7,7,6)};
        var close=Classic.Button(L.Close,"Cancel",115);
        close.DialogResult=DialogResult.Cancel;CancelButton=close;
        close.Dock=copy.Dock=open.Dock=DockStyle.Right;
        tips.SetToolTip(copy,L.NewCopyTip);
        tips.SetToolTip(open,L.OpenReadOnlyEnter);
        var shortcut=new Label{Text=L.EnterOpenCtrlDCopyCtrlF,Dock=DockStyle.Fill,
            ForeColor=Classic.Ink,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft};
        Panel Gap()=>new(){Width=6,Dock=DockStyle.Right};
        actions.Controls.AddRange([shortcut,open,Gap(),copy,Gap(),close]);
        var status=new StatusStrip{Renderer=Classic.Renderer,Font=Classic.Body,ShowItemToolTips=true};
        status.Items.AddRange(new ToolStripItem[]{file,skipped,count,total});
        controls.TabIndex=0;split.TabIndex=1;actions.TabIndex=2;
        Controls.AddRange([split,controls,title,actions,status]);
        Results.Visible=false;open.Enabled=copy.Enabled=false;
        Results.CurrentCellChanged+=(_,_)=>{if(!binding)Preview();};
        Results.ColumnHeaderMouseClick+=(_,e)=>{
            if(e.ColumnIndex<0)return;
            reverse=sort==e.ColumnIndex&&!reverse;sort=e.ColumnIndex;Filter();
        };
        Results.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0)Finish(false);};
        Search.TextChanged+=(_,_)=>Filter();
        Mine.CheckedChanged+=(_,_)=>Filter();
        From.ValueChanged+=(_,_)=>Filter();Until.ValueChanged+=(_,_)=>Filter();
        open.Click+=(_,_)=>Finish(false);copy.Click+=(_,_)=>Finish(true);
        reset.Click+=(_,_)=>{
            binding=true;Search.Clear();From.Checked=Until.Checked=Mine.Checked=false;binding=false;
            Filter();Search.Focus();
        };
        skipped.Click+=(_,_)=>MessageBox.Show(this,string.Join(Environment.NewLine,data.Skipped.Take(12))+(data.Skipped.Count>12?$"\n… (+{data.Skipped.Count-12})":""),Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
        Shown+=async(_,_)=>{
            Search.Focus();
            var ct=cancelLoad.Token;
            try{
                var result=await Task.Run(()=>model.Scan(ct),ct);
                if(ct.IsCancellationRequested)return;
                data=result;loaded=true;
                skipped.Text=L.SkippedPrefix+data.Skipped.Count+")";skipped.Visible=data.Skipped.Count!=0;
                Filter(model.CurrentFile);
            }catch(OperationCanceledException)when(ct.IsCancellationRequested){}
            catch(Exception ex){if(!ct.IsCancellationRequested)empty.Text=ex.GetBaseException().Message;}
        };
    }
    internal void Filter(string? preferred=null){
        if(binding||!loaded)return;
        preferred??=Selected?.Path;
        var rows=model.Filter(data.Entries,Search.Text,Mine.Checked,From.Checked?From.Value:null,Until.Checked?Until.Value:null,sort,reverse);
        binding=true;Results.SuspendLayout();
        try{
            Results.Rows.Clear();
            int select=0;
            foreach(var row in rows){
                var b=row.Bill;
                int i=Results.Rows.Add(b.Date.ToString("dd.MM.yyyy"),b.Number,b.Client.Name,b.Client.TaxId??"",b.Items.Count,row.Amount.ToString("N2"));
                Results.Rows[i].Tag=row;
                if(string.Equals(row.Path,preferred,StringComparison.OrdinalIgnoreCase))select=i;
            }
            foreach(DataGridViewColumn column in Results.Columns)
                column.HeaderCell.SortGlyphDirection=column.Index==sort?(reverse?SortOrder.Descending:SortOrder.Ascending):SortOrder.None;
            Results.Visible=rows.Length>0;empty.Visible=rows.Length==0;
            empty.Text=From.Checked&&Until.Checked&&From.Value.Date>Until.Value.Date?L.CheckTheDates:
                data.Entries.Count==0?L.TheRegisterIsEmptySaveAnInvoice:L.NoInvoicesFound;
            if(rows.Length>0)Results.CurrentCell=Results.Rows[select].Cells[0];
            heading.Text=Mine.Checked?L.ClientHistoryLabel+model.ClientName:L.InvoiceRegister;
            count.Text=(L.English ? $"  {rows.Length} / {data.Entries.Count} invoices  " : $"  {rows.Length} / {data.Entries.Count} ინვოისი  ");
            try{total.Text=rows.Sum(x=>x.Amount).ToString("N2")+" ₾  ";}catch(OverflowException){total.Text="—";}
        }finally{Results.ResumeLayout();binding=false;}
        Preview();
    }
    void Preview(){
        Lines.Rows.Clear();
        var row=Selected;
        open.Enabled=copy.Enabled=row!=null;
        if(row==null){file.Text=amount.Text="";details.Text=L.Products;return;}
        var b=row.Bill;
        file.Text=row.FileName;
        details.Text=$"№ {b.Number}   •   {b.Client.Name}   •   {b.Date:dd.MM.yyyy}";
        amount.Text=row.Amount.ToString("N2")+" ₾  ";
        int first=-1;
        foreach(var line in b.Items){
            int i=Lines.Rows.Add(line.Article??"",line.Name,line.Unit??"",line.Quantity.ToString("0.00##########################"),
                line.UnitPrice.ToString("N2"),InvoiceAmounts.Line(line.Quantity*line.UnitPrice));
            if(RegisterPresenter.MatchesItem(line,Search.Text)){
                if(first<0)first=i;
                Lines.Rows[i].DefaultCellStyle.BackColor=Classic.Match;
            }
        }
        Lines.ClearSelection();
        if(first>=0&&first>=Lines.DisplayedRowCount(false))Lines.FirstDisplayedScrollingRowIndex=first;
    }
    void MoveBy(int delta){
        if(Selected==null)return;
        int i=Math.Clamp(Results.CurrentCell!.RowIndex+delta,0,Results.RowCount-1);
        Results.CurrentCell=Results.Rows[i].Cells[0];Results.Focus();
    }
    void Finish(bool duplicate){
        if(Selected==null)return;
        Picked=new RegisterPick(Selected,duplicate);DialogResult=DialogResult.OK;
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys key){
        if(key==(Keys.Control|Keys.F)){Search.Focus();Search.SelectAll();return true;}
        if(key==(Keys.Control|Keys.D)){Finish(true);return true;}
        if(key==Keys.Enter&&(Results.Focused||Lines.Focused||Search.Focused)){Finish(false);return true;}
        if(key==Keys.Down&&Search.Focused&&Selected!=null){Results.Focus();return true;}
        if(key==Keys.F6){if(Results.Focused)Lines.Focus();else Results.Focus();return true;}
        return base.ProcessCmdKey(ref msg,key);
    }
    protected override void Dispose(bool disposing){
        if(disposing&&!IsDisposed){cancelLoad.Cancel();cancelLoad.Dispose();tips.Dispose();}
        base.Dispose(disposing);
    }
}
