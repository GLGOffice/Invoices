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
    readonly CheckBox full=new(){Text=(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Full Drive access for existing folders" : "ყველა ფაილზე წვდომა • არსებული საქაღალდეებისთვის"),AutoSize=true};
    readonly ListBox folders=new(){Dock=DockStyle.Fill,HorizontalScrollbar=true};
    readonly TextBox name=new(){Width=212,PlaceholderText=(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "New folder" : "ახალი საქაღალდე")};
    readonly TextBox report=new(){ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill};
    readonly ToolStrip commands=new(){GripStyle=ToolStripGripStyle.Hidden,Dock=DockStyle.Fill};
    readonly ToolStripStatusLabel status=new(){Spring=true,TextAlign=ContentAlignment.MiddleLeft};
    readonly ToolStripButton login,logout,cancel,sync,refresh,browse;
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
        login=Tool((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Sign in" : "შესვლა"),"SignIn",Login);
        logout=Tool((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Sign out" : "გასვლა"),"SignOut",()=>Run(async ct=>{
            try{await drive.Disconnect(ct);}
            finally{folders.Items.Clear();SelectLibrary(new());}
        }));
        refresh=Tool((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Refresh" : "განახლება"),"Refresh",()=>Run(LoadFolders));
        sync=Tool((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Sync" : "სინქრონიზაცია"),"Sync",()=>Run(Synchronize));
        browse=Tool((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Drive files" : "Drive ფაილები"),"Browse",()=>Run(Browse));
        folders.AccessibleName=(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Google Drive • Folders" : "Google Drive • საქაღალდეები");
        cancel=Tool((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Cancel" : "გაუქმება"),"Cancel",()=>running?.Cancel());
        body.Controls.Add(commands);body.Controls.Add(account);body.Controls.Add(full);body.Controls.Add(folders);
        var row=new FlowLayoutPanel{Dock=DockStyle.Fill};
        Button ButtonFor(string text,string icon,Action action)
        {
            var b=new Button{Text=text,Image=iconLoader(icon),TextImageRelation=TextImageRelation.ImageBeforeText,AutoSize=true};
            b.Click+=(_,_)=>action();return b;
        }
        create=ButtonFor((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Create" : "შექმნა"),"Create",()=>Run(async ct=>{
            if(name.Text.Trim().Length==0)throw new InvalidDataException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Enter a name." : "შეიყვანეთ სახელი."));
            var folder=await drive.Create(name.Text.Trim(),ct);
            SelectLibrary(new(){Account=drive.Email,Folder=folder.Id,Name=folder.Name});await LoadFolders(ct);
        }));
        use=ButtonFor((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Select" : "არჩევა"),"OK",()=>Run(ct=>{
            if(folders.SelectedItem is FolderItem item)SelectLibrary(new(){Account=drive.Email,Folder=item.Item.Id,Name=item.Item.Name});
            return Task.CompletedTask;
        }));
        row.Controls.AddRange([use,name,create,ButtonFor((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Local copies" : "ლოკალური ასლები"),"Browse",()=>Process.Start(new ProcessStartInfo(store.Cache){UseShellExecute=true}))]);
        body.Controls.Add(row);
        body.Controls.Add(new Label{Dock=DockStyle.Fill,Text=(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "XML ↔ Drive     •     Invoices, clients, categories and prices     •     No automatic deletion" : "XML ↔ Drive     •     Clients.xml + Prices.xml     •     ფაილები ავტომატურად არ იშლება")});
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
        cancel.Enabled=!idle;browse.Enabled=idle&&connected;
        use.Enabled=refresh.Enabled=folders.Enabled=name.Enabled=create.Enabled=idle&&connected;
        sync.Enabled=idle&&connected&&selected.Account==drive.Email&&selected.Folder!=null;
        if(connected)full.Checked=drive.FullAccess;
        account.Text=(drive.Email??"Google Drive")+"     •     "+(selected.Name??(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Local" : "ლოკალური"));
        status.Text=idle?store.Cache:(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Working…" : "მიმდინარეობს…");
    }
    async void Run(Func<CancellationToken,Task> action)
    {
        if(running!=null)return;
        using var cts=new CancellationTokenSource();
        running=cts;PaintState();
        try{await action(cts.Token);}
        catch(OperationCanceledException){report.Text=cts.IsCancellationRequested?(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Cancelled" : "გაუქმებულია"):(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Request timed out" : "მოთხოვნის დრო ამოიწურა");}
        catch(Exception e){report.Text=e.GetBaseException().Message;}
        finally{running=null;PaintState();if(closePending)Close();}
    }
    async Task Browse(CancellationToken ct)
    {
        if(folders.SelectedItem is not FolderItem folder)throw new InvalidOperationException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Choose a Drive folder" : "აირჩიეთ Drive საქაღალდე"));
        var remote=drive.Folder(folder.Item.Id);
        var files=(await remote.List(ct)).Where(x=>!Workspace.Reserved(x.Name)&&
            new[]{".xml",".xlsm",".xlsx"}.Contains(Path.GetExtension(x.Name),StringComparer.OrdinalIgnoreCase))
            .OrderBy(x=>x.Name).Select(x=>new FolderItem(x)).ToList();
        if(files.Count==0){report.Text=(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "No XML or Excel files found" : "XML / Excel • ვერ მოიძებნა");return;}
        using var dlg=new Form{Text="Google Drive • "+folder.Item.Name,ClientSize=new(640,410),StartPosition=FormStartPosition.CenterParent};
        var list=new ListBox{Dock=DockStyle.Fill,HorizontalScrollbar=true,AccessibleName=(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Drive files" : "Drive ფაილები")};
        var query=new TextBox{Dock=DockStyle.Top,PlaceholderText=(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Search Google Drive" : "ძებნა Google Drive-ში"),AccessibleName=(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Find file" : "ფაილის ძებნა")};
        var ok=new Button{Text=(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Open" : "გახსნა"),Dock=DockStyle.Bottom,Height=34,DialogResult=DialogResult.OK};
        dlg.Controls.AddRange([list,query,ok]);dlg.AcceptButton=ok;
        void Filter()=>list.DataSource=files.Where(x=>x.Item.Name.Contains(query.Text,StringComparison.OrdinalIgnoreCase)).ToList();
        query.TextChanged+=(_,_)=>Filter();list.DoubleClick+=(_,_)=>ok.PerformClick();Filter();
        if(dlg.ShowDialog(this)!=DialogResult.OK||list.SelectedItem is not FolderItem pick)return;
        byte[] bytes=await remote.Get(pick.Item,ct);
        ct.ThrowIfCancellationRequested();
        using var stream=new MemoryStream(bytes,false);
        if(pick.Item.Name.EndsWith(".xml",StringComparison.OrdinalIgnoreCase))
        {
            var file=pick.Item.Name;
            if(Path.GetFileName(file)!=file||file.IndexOfAny(Path.GetInvalidFileNameChars())>=0||files.Count(f=>string.Equals(f.Item.Name,file,StringComparison.OrdinalIgnoreCase))!=1)
                throw new IOException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Drive • Check the file name" : "Drive • შეამოწმეთ ფაილის სახელი"));
            _=Documents.Read<GLGOffice.Invoices.Models.InvoiceType>(stream);
            if(folder.Item.Id!=selected.Folder)SelectLibrary(new(){Account=drive.Email,Folder=folder.Item.Id,Name=folder.Item.Name});
            var dest=Path.Combine(store.Cache,file);
            if(File.Exists(dest))
            {
                if(!bytes.SequenceEqual(File.ReadAllBytes(dest)))throw new IOException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "The local file differs. Sync the folder first." : "ფაილი განსხვავდება • ჯერ დაასინქრონეთ საქაღალდე"));
            }
            else
            {
                string temp=dest+"."+Guid.NewGuid().ToString("N")+".tmp";
                try{await File.WriteAllBytesAsync(temp,bytes,ct);File.Move(temp,dest);}
                finally{File.Delete(temp);}
            }
            store.DriveInvoice=dest;
        }
        else
        {
            var data=await Task.Run(()=>Warehouse.Read(stream),ct);
            ct.ThrowIfCancellationRequested();
            store.DriveProducts=data;store.DriveCatalogName=pick.Item.Name;
        }
        closePending=true;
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
            report.Text=(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Google OAuth • Confirm sign-in in your browser." : "Google OAuth • ბრაუზერში დაადასტურეთ შესვლა.");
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
        report.Text=list.Count==0?(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Create a folder." : "შექმენით ახალი საქაღალდე."):(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Choose a folder and click Select." : "აირჩიეთ საქაღალდე და დააჭირეთ „არჩევა“.");
    }
    async Task Synchronize(CancellationToken ct)
    {
        if(folders.SelectedItem is FolderItem focused&&focused.Item.Id!=selected.Folder)
            throw new InvalidOperationException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Click Select to confirm the folder." : "დაადასტურეთ საქაღალდე ღილაკით „არჩევა“."));
        if(MessageBox.Show(this,(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? $"{selected.Account}  •  {selected.Name}\n\nSync invoices, clients, categories and prices both ways?" : $"{selected.Account}  •  {selected.Name}\n\nინვოისები და Clients.xml + Prices.xml ორივე მიმართულებით გადაიცემა. გაგრძელება?"),Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        var remote=drive.Folder(selected.Folder!);
        var progress=new Progress<string>(s=>{if(!IsDisposed&&running!=null)status.Text=s;});
        var results=await Task.Run(()=>store.Sync(remote,progress,ct),ct);
        report.Text=results.Count==0?(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "No changes" : "ცვლილებები არ არის"):string.Join(Environment.NewLine,results);
    }
}
