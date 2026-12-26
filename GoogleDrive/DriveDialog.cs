using GLGOffice.Sync.Abstractions;
using GLGOffice.Drive;
using GLGOffice.Invoices.Services;

using System.Diagnostics;

namespace GLGOffice.Invoices.Forms;

internal sealed class DriveDialog:Form
{
    readonly DriveSession drive;
    readonly Workspace store;
    readonly string path;
    Library selected;
    readonly Label account=new(){AutoSize=true};
    readonly CheckBox full=new(){Text="ყველა ფაილზე წვდომა • არსებული საქაღალდეებისთვის",AutoSize=true};
    readonly ListBox folders=new(){Dock=DockStyle.Fill,HorizontalScrollbar=true};
    readonly TextBox name=new(){Width=212,PlaceholderText="ახალი საქაღალდე"};
    readonly TextBox report=new(){ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill};
    readonly ToolStrip commands=new(){GripStyle=ToolStripGripStyle.Hidden,Dock=DockStyle.Fill};
    readonly ToolStripStatusLabel status=new(){Spring=true,TextAlign=ContentAlignment.MiddleLeft};
    readonly ToolStripButton login,logout,cancel,sync,refresh,import;
    readonly Button create,use;
    CancellationTokenSource? running;
    bool closePending;
    public DriveDialog(Workspace workspace,string home,Func<string,Image> iconLoader)
    {
        store=workspace;drive=new(home);path=Path.Combine(home,"Library.xml");
        selected=File.Exists(path)?Documents.Load<Library>(path):new();
        Text="GLGOffice • Google Drive";StartPosition=FormStartPosition.CenterParent;
        ClientSize=new Size(760,535);MinimumSize=new Size(700,475);
        var body=new TableLayoutPanel{Dock=DockStyle.Fill,RowCount=8,ColumnCount=1,Padding=new Padding(8)};
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        foreach(int h in new[]{36,26,28,0,41,32,128,26})body.RowStyles.Add(new RowStyle(h==0?SizeType.Percent:SizeType.Absolute,h==0?100:h));
        Controls.Add(body);
        ToolStripButton Tool(string text,string icon,Action action)
        {
            var b=new ToolStripButton(text,iconLoader(icon),(_,_)=>action());commands.Items.Add(b);return b;
        }
        login=Tool("შესვლა","SignIn",Login);
        logout=Tool("გასვლა","SignOut",()=>Run(async ct=>{
            try{await drive.Disconnect(ct);}
            finally{folders.Items.Clear();SelectLibrary(new());}
        }));
        refresh=Tool("განახლება","Refresh",()=>Run(LoadFolders));
        sync=Tool("სინქრონიზაცია","Sync",()=>Run(Synchronize));
        import=Tool("XML იმპორტი","Import",Import);
        cancel=Tool("გაუქმება","Cancel",()=>running?.Cancel());
        body.Controls.Add(commands);body.Controls.Add(account);body.Controls.Add(full);body.Controls.Add(folders);
        var row=new FlowLayoutPanel{Dock=DockStyle.Fill};
        Button ButtonFor(string text,string icon,Action action)
        {
            var b=new Button{Text=text,Image=iconLoader(icon),TextImageRelation=TextImageRelation.ImageBeforeText,AutoSize=true};
            b.Click+=(_,_)=>action();return b;
        }
        create=ButtonFor("შექმნა","Create",()=>Run(async ct=>{
            if(name.Text.Trim().Length==0)throw new InvalidDataException("შეიყვანეთ სახელი.");
            var folder=await drive.Create(name.Text.Trim(),ct);
            SelectLibrary(new(){Account=drive.Email,Folder=folder.Id,Name=folder.Name});await LoadFolders(ct);
        }));
        use=ButtonFor("არჩევა","OK",()=>Run(ct=>{
            if(folders.SelectedItem is FolderItem item)SelectLibrary(new(){Account=drive.Email,Folder=item.Item.Id,Name=item.Item.Name});
            return Task.CompletedTask;
        }));
        row.Controls.AddRange([use,name,create,ButtonFor("ლოკალური ასლები","Browse",()=>Process.Start(new ProcessStartInfo(store.Cache){UseShellExecute=true}))]);
        body.Controls.Add(row);
        body.Controls.Add(new Label{Dock=DockStyle.Fill,Text="XML ↔ Drive     •     Clients.xml + Prices.xml     •     ფაილები ავტომატურად არ იშლება"});
        body.Controls.Add(report);
        var foot=new StatusStrip();foot.Items.Add(status);body.Controls.Add(foot);
        folders.DoubleClick+=(_,_)=>use.PerformClick();
        FormClosing+=(_,e)=>{if(running!=null){e.Cancel=true;closePending=true;running.Cancel();}};
        FormClosed+=(_,_)=>drive.Dispose();
        Shown+=(_,_)=>{PaintState();if(drive.Configured)Login();};
    }
    record FolderItem(Entry Item)
    {
        public override string ToString()=>Item.Name+"    •    "+Item.Id;
    }
    void SelectLibrary(Library value)
    {
        store.Select(value.Account,value.Folder);
        Documents.Write(path,value);selected=value;
    }
    void PaintState()
    {
        bool idle=running==null,connected=drive.Email!=null;
        login.Enabled=idle&&!connected;
        logout.Enabled=idle&&(connected||drive.Configured);
        full.Enabled=idle&&!connected&&!drive.Configured;
        cancel.Enabled=!idle;import.Enabled=idle;
        use.Enabled=refresh.Enabled=folders.Enabled=name.Enabled=create.Enabled=idle&&connected;
        sync.Enabled=idle&&connected&&selected.Account==drive.Email&&selected.Folder!=null;
        if(connected)full.Checked=drive.FullAccess;
        account.Text=(drive.Email??"Google Drive")+"     •     "+(selected.Name??"ლოკალური");
        status.Text=idle?store.Cache:"მიმდინარეობს…";
    }
    async void Run(Func<CancellationToken,Task> action)
    {
        if(running!=null)return;
        using var cts=new CancellationTokenSource();
        running=cts;PaintState();
        try{await action(cts.Token);}
        catch(OperationCanceledException){report.Text=cts.IsCancellationRequested?"გაუქმებულია":"მოთხოვნის დრო ამოიწურა";}
        catch(Exception e){report.Text=e.GetBaseException().Message;}
        finally{running=null;PaintState();if(closePending)Close();}
    }
    void Import()
    {
        using var pick=new OpenFileDialog{Filter="Invoice XML|*.xml",Multiselect=true};
        if(pick.ShowDialog(this)!=DialogResult.OK)return;
        Run(async ct=>{
            report.Clear();
            foreach(var source in pick.FileNames.OrderBy(File.GetLastWriteTimeUtc))
            {
                ct.ThrowIfCancellationRequested();
                try{await Task.Run(()=>store.Import(source),ct);report.AppendText("+ "+Path.GetFileName(source)+Environment.NewLine);}
                catch(Exception e) when(e is not OperationCanceledException){report.AppendText("! "+e.GetBaseException().Message+Environment.NewLine);}
            }
        });
    }
    void Login()
    {
        string? file=null;
        if(!drive.Configured)
        {
            using var pick=new OpenFileDialog{Title="Google OAuth • Desktop client JSON",Filter="Google OAuth|*.json"};
            if(pick.ShowDialog(this)!=DialogResult.OK)return;
            file=pick.FileName;
        }
        Run(async ct=>{
            report.Text="Google OAuth • ბრაუზერში დაადასტურეთ შესვლა.";
            await drive.Connect(file,full.Checked,ct);
            if(selected.Account!=null&&selected.Account!=drive.Email)SelectLibrary(new());
            await LoadFolders(ct);
        });
    }
    async Task LoadFolders(CancellationToken ct)
    {
        var list=await drive.Folders(ct);
        folders.Items.Clear();
        foreach(var item in list.OrderBy(i=>i.Name))
        {
            int index=folders.Items.Add(new FolderItem(item));
            if(item.Id==selected.Folder)folders.SelectedIndex=index;
        }
        report.Text=list.Count==0?"შექმენით ახალი საქაღალდე.":"აირჩიეთ საქაღალდე და დააჭირეთ „არჩევა“.";
    }
    async Task Synchronize(CancellationToken ct)
    {
        if(folders.SelectedItem is FolderItem focused&&focused.Item.Id!=selected.Folder)
            throw new InvalidOperationException("დაადასტურეთ საქაღალდე ღილაკით „არჩევა“.");
        if(MessageBox.Show(this,$"{selected.Account}  •  {selected.Name}\n\nინვოისები და Clients.xml + Prices.xml ორივე მიმართულებით გადაიცემა. გაგრძელება?",Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        var remote=drive.Folder(selected.Folder!);
        var progress=new Progress<string>(s=>{if(!IsDisposed&&running!=null)status.Text=s;});
        var results=await Task.Run(()=>store.Sync(remote,progress,ct),ct);
        report.Text=results.Count==0?"ცვლილებები არ არის":string.Join(Environment.NewLine,results);
    }
}
