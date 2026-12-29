using GLGOffice.Clients;

// The two WinForms hosts share this view. A dialog owns one search session.
// Selecting a row does not modify the caller until the user accepts the result.
internal sealed class RegistryDialog : Form
{
    static string T(string en,string ka)=>L.English?en:ka;
    internal static string Command=>T("Search registry…","რეესტრში ძიება…");
    internal static string Hint=>T("Search the public registry by name or VAT ID","საჯარო რეესტრში ძიება სახელით ან ს/კ-ით");
    readonly TextBox query=new(){Dock=DockStyle.Fill,MaxLength=200,AccessibleName=Hint,TabIndex=0};
    readonly ListView rows=new(){Dock=DockStyle.Fill,View=View.Details,MultiSelect=false,FullRowSelect=true,
        HeaderStyle=ColumnHeaderStyle.Nonclickable,HideSelection=false,ShowItemToolTips=true,TabIndex=2,AccessibleName=Command};
    readonly Label info=new(){Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false,AutoEllipsis=true};
    readonly Button find,previous,next,choose;
    RegistrySearch? service;
    RegistryPage? results;
    CancellationTokenSource? pending;
    internal Button UseSelection=>choose;
    internal RegistryEntity? Accepted { get; private set; }
    internal RegistryEntity? Selection=>rows.SelectedItems.Count==1?rows.SelectedItems[0].Tag as RegistryEntity:null;

    internal RegistryDialog(string term,Func<string,Image> icon,Icon appIcon)
    {
        Text=T("Public Registry of Georgia","საქართველოს საჯარო რეესტრი");
        Icon=appIcon;
        Font=Luna.Body;
        AutoScaleMode=AutoScaleMode.Dpi;
        StartPosition=FormStartPosition.CenterParent;
        BackColor=Luna.Wash;
        ForeColor=Luna.Ink;
        ClientSize=new Size(876,411);
        MinimumSize=new Size(710,328);
        ShowInTaskbar=MinimizeBox=false;
        Button Action(string title,string image,int width,int tab)=>new RaisedButton{
            Text=title,AccessibleName=title,Font=Luna.Toolbar,Image=icon(image),TabIndex=tab,
            TextImageRelation=TextImageRelation.ImageBeforeText,Width=width,Height=30,Margin=new Padding(3,0,3,0)};
        var head=new PaneHeader();
        head.Controls.AddRange([PaneHeader.Title(Hint),new PictureBox{Dock=DockStyle.Left,Width=26,
            SizeMode=PictureBoxSizeMode.CenterImage,BackColor=Color.Transparent,Image=icon("World")}]);
        var search=new Panel{Dock=DockStyle.Top,Height=42,Padding=new Padding(8,6,8,6),TabIndex=0};
        find=Action(L.Find,"Find",125,1);
        find.Dock=DockStyle.Right;
        var input=new Panel{Dock=DockStyle.Fill,Padding=new Padding(0,3,7,0),TabIndex=0};
        query.PlaceholderText=T("Registered name or ID","რეგისტრირებული სახელი ან კოდი");
        query.Text=term;
        input.Controls.Add(query);
        search.Controls.AddRange([input,find]);
        rows.Columns.Add(L.VATID,114);
        rows.Columns.Add(T("Name","სახელი"));
        rows.Columns.Add(T("Legal form","სამართლებრივი ფორმა"));
        rows.Columns.Add(T("Status","სტატუსი"));
        rows.Resize+=(_,_)=>FitColumns();
        var list=new Panel{Dock=DockStyle.Fill,Padding=new Padding(8,0,8,0),TabIndex=1};
        list.Controls.Add(rows);
        var foot=new Panel{Dock=DockStyle.Bottom,Height=43,Padding=new Padding(5,6,5,6),TabIndex=3,BackColor=Luna.PanelColor};
        var right=new FlowLayoutPanel{Dock=DockStyle.Right,Width=306,WrapContents=false,TabIndex=1};
        choose=Action(T("Use selection","არჩევა"),"OK",158,0);
        var close=Action(L.Cancel,"Cancel",130,1);
        close.DialogResult=DialogResult.Cancel;
        right.Controls.AddRange([choose,close]);
        var left=new FlowLayoutPanel{Dock=DockStyle.Left,Width=226,WrapContents=false,TabIndex=0};
        previous=Action(T("Previous","წინა"),"Up",103,0);
        next=Action(T("Next","შემდეგი"),"Down",106,1);
        left.Controls.AddRange([previous,next]);
        info.Text="enreg.reestri.gov.ge";
        foot.Controls.AddRange([info,right,left]);
        Controls.AddRange([list,search,head,foot]);
        CancelButton=close;
        AcceptButton=find;
        find.Click+=async(_,_)=>await Search(0);
        previous.Click+=async(_,_)=>await Search(results!.Page-1);
        next.Click+=async(_,_)=>await Search(results!.Page+1);
        query.TextChanged+=(_,_)=>{ResetResults();info.Text="enreg.reestri.gov.ge";};
        query.Enter+=(_,_)=>AcceptButton=find;
        rows.Enter+=(_,_)=>AcceptButton=choose;
        query.KeyDown+=(_,e)=>{
            if(e.KeyCode==Keys.Down&&rows.Items.Count>0){rows.Focus();e.SuppressKeyPress=true;}
        };
        rows.SelectedIndexChanged+=(_,_)=>choose.Enabled=pending==null&&Selection!=null;
        rows.ItemActivate+=(_,_)=>choose.PerformClick();
        choose.Click+=(_,_)=>{if(Selection is {} selected&&pending==null){Accepted=selected;DialogResult=DialogResult.OK;}};
        Shown+=(_,_)=>{if(results==null){query.Focus();query.SelectAll();}};
        FormClosing+=(_,_)=>pending?.Cancel();
        ResetResults();
    }

    void FitColumns()
    {
        int w=rows.ClientSize.Width-LogicalToDeviceUnits(6);
        if(w<300)return;
        rows.Columns[0].Width=LogicalToDeviceUnits(114);
        rows.Columns[2].Width=w*27/100;
        rows.Columns[3].Width=w*20/100;
        rows.Columns[1].Width=w-rows.Columns[0].Width-rows.Columns[2].Width-rows.Columns[3].Width;
    }
    void ResetResults()
    {
        results=null;
        rows.Items.Clear();
        previous.Enabled=next.Enabled=choose.Enabled=false;
        find.Enabled=query.Text.Trim().Length>=2;
        AcceptButton=find;
    }
    async Task Search(int page)
    {
        if(pending!=null)return;
        using var cancel=pending=new();
        query.ReadOnly=true;
        ResetResults();
        find.Enabled=false;
        info.Text=T("Searching…","იძებნება…");
        try{
            if(page==0){
                service?.Dispose();
                service=new RegistrySearch();
            }
            var result=page==0?await service!.FindAsync(query.Text,cancel.Token):await service!.GoToAsync(page,cancel.Token);
            if(!cancel.IsCancellationRequested&&!IsDisposed)Display(result);
        }catch(Exception ex) when(ex is HttpRequestException or InvalidDataException or OperationCanceledException or ArgumentException or InvalidOperationException){
            if(cancel.IsCancellationRequested||IsDisposed)return;
            info.Text=T("Search failed","ძიება ვერ მოხერხდა");
            MessageBox.Show(this,ex is ArgumentException or InvalidDataException?ex.Message:
                T("Could not reach the registry. Try again or enter details manually.","რეესტრთან კავშირი ვერ დამყარდა. სცადეთ ხელახლა ან შეიყვანეთ მონაცემები ხელით."),
                Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }finally{
            pending=null;
            if(!IsDisposed){
                query.ReadOnly=false;
                find.Enabled=query.Text.Trim().Length>=2;
                choose.Enabled=Selection!=null;
            }
        }
    }

    internal void Display(RegistryPage page)
    {
        results=page;
        rows.BeginUpdate();
        try{
            rows.Items.Clear();
            foreach(var row in page.Rows){
                string[] cells=[row.TaxId,row.Name,row.LegalForm,row.Status];
                var item=new ListViewItem(cells){Tag=row,ToolTipText=string.Join("  ·  ",cells)};
                if(rows.Items.Count%2!=0)item.BackColor=Luna.Wash;
                rows.Items.Add(item);
            }
        }finally{rows.EndUpdate();}
        FitColumns();
        previous.Enabled=page.Page>1;
        next.Enabled=page.HasNext;
        info.Text=page.Total==0?T("No matches","ვერ მოიძებნა"):T($"Page {page.Page} • {page.Total} results",$"გვ. {page.Page} • სულ {page.Total}");
        if(rows.Items.Count>0){
            rows.Items[0].Selected=rows.Items[0].Focused=true;
            rows.Focus();
            AcceptButton=choose;
        }else query.Focus();
    }
    protected override void Dispose(bool disposing)
    {
        if(disposing){
            pending?.Cancel();
            service?.Dispose();
        }
        base.Dispose(disposing);
    }
}
