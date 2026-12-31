using GLGOffice.Sync.Abstractions;
using GLGOffice.Drive;
using GLGOffice.Invoices.Services;

using System.Diagnostics;

namespace GLGOffice.Invoices.Forms;

internal sealed class DriveDialog:Form
{
    static bool English=>System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en";
    readonly DriveSession drive;
    readonly Workspace store;
    readonly ShowSyncReview? review;
    Library selected;
    readonly Label account=new(){Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true,UseMnemonic=false};
    readonly TableLayoutPanel body=new(){Dock=DockStyle.Fill,RowCount=8,ColumnCount=1,Padding=new Padding(8)};
    readonly FlowLayoutPanel row=new(){Dock=DockStyle.Fill,WrapContents=false};
    bool? expanded;
    readonly CheckBox full=new(){Text=(English ? "Full Drive access for existing folders" : "ყველა ფაილზე წვდომა • არსებული საქაღალდეებისთვის"),AutoSize=true};
    readonly ListBox folders=new(){Dock=DockStyle.Fill,HorizontalScrollbar=true};
    readonly TextBox name=new(){Width=212,PlaceholderText=(English ? "New folder" : "ახალი საქაღალდე")};
    readonly TextBox report=new(){ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,Dock=DockStyle.Fill};
    readonly ToolStrip commands=new(){GripStyle=ToolStripGripStyle.Hidden,Dock=DockStyle.Fill};
    readonly ToolStripStatusLabel status=new(){Spring=true,TextAlign=ContentAlignment.MiddleLeft};
    readonly ToolStripButton login,logout,cancel,sync,refresh,browse;
    readonly Button create,use;
    CancellationTokenSource? running;
    bool closePending;
    public DriveDialog(Workspace workspace,string home,Func<string,Image> iconLoader,ShowSyncReview? review)
    {
        this.review=review;
        store=workspace;drive=new(home);var path=Path.Combine(home,"Library.xml");
        selected=File.Exists(path)?Documents.Load<Library>(path):new();
        if(!store.Matches(selected))selected=new();
        Text="GLGOffice • Google Drive";StartPosition=FormStartPosition.CenterParent;
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        Font=new Font("Segoe UI",9.25f);
        BackColor=SystemInformation.HighContrast?SystemColors.Control:Color.FromArgb(229,239,251);
        ClientSize=new Size(760,256);
        name.AccessibleName=name.PlaceholderText;
        report.AccessibleName=English?"Sync log":"სინქრონიზაციის ჟურნალი";
        commands.AccessibleName="Google Drive";
        report.Text=English?"Sign in to select a Google Drive folder. On first sign-in, choose your desktop OAuth client JSON.":
            "Drive-ის საქაღალდის ასარჩევად შედით ანგარიშში. პირველად შესვლისას აირჩიეთ OAuth-ის დესკტოპ კლიენტის JSON ფაილი.";
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        foreach(int h in new[]{36,35,28,0,41,30,128,26})body.RowStyles.Add(new RowStyle(h==0?SizeType.Percent:SizeType.Absolute,h==0?100:h));
        Controls.Add(body);
        ToolStripButton Tool(string text,string icon,Action action)
        {
            var b=new ToolStripButton(text,iconLoader(icon),(_,_)=>action()){AccessibleName=text,ToolTipText=text};commands.Items.Add(b);return b;
        }
        login=Tool((English ? "Sign in" : "შესვლა"),"SignIn",Login);
        logout=Tool((English ? "Sign out" : "გასვლა"),"SignOut",()=>Run(async ct=>{
            try{await drive.Disconnect(ct);}
            finally{folders.Items.Clear();SelectLibrary(new());}
        }));
        refresh=Tool((English ? "Refresh" : "განახლება"),"Refresh",()=>Run(LoadFolders));
        sync=Tool((English ? "Sync" : "სინქრონიზაცია"),"Sync",()=>Run(Synchronize));
        browse=Tool((English ? "Drive files" : "Drive ფაილები"),"Browse",()=>Run(Browse));
        folders.AccessibleName=(English ? "Google Drive • Folders" : "Google Drive • საქაღალდეები");
        cancel=Tool((English ? "Cancel" : "გაუქმება"),"Cancel",()=>running?.Cancel());
        body.Controls.Add(commands,0,0);
        var identity=new Panel{Dock=DockStyle.Fill,Margin=Padding.Empty};
        var local=ButtonFor(English?"Local copies":"ლოკალური ასლები","Folder",()=>{
            Directory.CreateDirectory(store.Cache);
            Process.Start(new ProcessStartInfo(store.Cache){UseShellExecute=true});
        });
        local.Dock=DockStyle.Right;
        identity.Controls.AddRange([account,local]);
        body.Controls.Add(identity,0,1);
        body.Controls.Add(full,0,2);body.Controls.Add(folders,0,3);
        Button ButtonFor(string text,string icon,Action action)
        {
            var b=new Button{Text=text,AccessibleName=text,Image=iconLoader(icon),UseVisualStyleBackColor=true,TextImageRelation=TextImageRelation.ImageBeforeText,AutoSize=true};
            b.Click+=(_,_)=>action();return b;
        }
        create=ButtonFor((English ? "Create" : "შექმნა"),"Create",()=>Run(async ct=>{
            if(name.Text.Trim().Length==0)throw new InvalidDataException((English ? "Enter a name." : "შეიყვანეთ სახელი."));
            var folder=await drive.Create(name.Text.Trim(),ct);
            SelectLibrary(new(){Account=drive.Email,Folder=folder.Id,Name=folder.Name});await LoadFolders(ct);
        }));
        use=ButtonFor((English ? "Select" : "არჩევა"),"OK",()=>Run(ct=>{
            if(folders.SelectedItem is FolderItem item)SelectLibrary(new(){Account=drive.Email,Folder=item.Item.Id,Name=item.Item.Name});
            return Task.CompletedTask;
        }));
        row.Controls.AddRange([use,name,create]);
        body.Controls.Add(row,0,4);
        body.Controls.Add(new Label{Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Text=(English ? "XML ↔ Drive     •     Invoices, clients, categories and prices     •     No automatic deletion" : "XML ↔ Drive   •   ინვოისები, კლიენტები, კატეგორიები და ფასები   •   წაშლის გარეშე")},0,5);
        body.Controls.Add(report,0,6);
        var foot=new StatusStrip();foot.Items.Add(status);body.Controls.Add(foot,0,7);
        folders.DoubleClick+=(_,_)=>use.PerformClick();
        FormClosing+=(_,e)=>{if(running!=null){e.Cancel=true;closePending=true;running.Cancel();}};
        FormClosed+=(_,_)=>drive.Dispose();
        Load+=(_,_)=>PaintState();
        Shown+=(_,_)=>{if(drive.Configured)Login();};
    }
    record FolderItem(Entry Item)
    {
        public override string ToString()=>Item.Name+"    •    "+Item.Id;
    }
    void SelectLibrary(Library value)
    {
        store.SelectAndRemember(value);
        selected=value;
    }
    void PaintState()
    {
        bool idle=running==null,connected=drive.Email!=null;
        if(expanded!=connected){
            expanded=connected;
            body.SuspendLayout();
            try{
                folders.Visible=row.Visible=connected;
                body.RowStyles[3].SizeType=connected?SizeType.Percent:SizeType.Absolute;
                body.RowStyles[3].Height=connected?100:0;
                body.RowStyles[4].Height=connected?LogicalToDeviceUnits(41):0;
                body.RowStyles[6].SizeType=connected?SizeType.Absolute:SizeType.Percent;
                body.RowStyles[6].Height=connected?LogicalToDeviceUnits(100):100;
                MinimumSize=SizeFromClientSize(LogicalToDeviceUnits(new Size(710,connected?392:236)));
                if(WindowState==FormWindowState.Normal){
                    int center=Top+Height/2;
                    ClientSize=new Size(ClientSize.Width,LogicalToDeviceUnits(connected?479:250));
                    var screen=Screen.FromControl(this).WorkingArea;
                    Top=Math.Max(screen.Top,Math.Min(screen.Bottom-Height,center-Height/2));
                }
            }finally{body.ResumeLayout();}
        }
        login.Enabled=idle&&!connected;
        logout.Enabled=idle&&(connected||drive.Configured);
        full.Enabled=idle&&!connected&&!drive.Configured;
        cancel.Enabled=!idle;browse.Enabled=idle&&connected;
        use.Enabled=refresh.Enabled=folders.Enabled=name.Enabled=create.Enabled=idle&&connected;
        sync.Enabled=idle&&connected&&selected.Account==drive.Email&&selected.Folder!=null&&store.Matches(selected);
        if(connected)full.Checked=drive.FullAccess;
        account.Text=(drive.Email??"Google Drive")+"     •     "+(selected.Name??(English ? "Local" : "ლოკალური"));
        status.Text=idle?store.Cache:(English ? "Working…" : "მიმდინარეობს…");
    }
    async void Run(Func<CancellationToken,Task> action)
    {
        if(running!=null)return;
        using var cts=new CancellationTokenSource();
        running=cts;PaintState();
        try{await action(cts.Token);}
        catch(OperationCanceledException){report.Text=cts.IsCancellationRequested?(English ? "Cancelled" : "გაუქმებულია"):(English ? "Request timed out" : "მოთხოვნის დრო ამოიწურა");}
        catch(Exception e){report.Text=e.GetBaseException().Message;}
        finally{running=null;PaintState();if(closePending)Close();}
    }
    async Task Browse(CancellationToken ct)
    {
        if(folders.SelectedItem is not FolderItem folder)throw new InvalidOperationException((English ? "Choose a Drive folder" : "აირჩიეთ Drive საქაღალდე"));
        var remote=drive.Folder(folder.Item.Id);
        var files=(await remote.List(ct)).Where(x=>!Workspace.Reserved(x.Name)&&
            new[]{".xml",".xlsm",".xlsx"}.Contains(Path.GetExtension(x.Name),StringComparer.OrdinalIgnoreCase))
            .OrderBy(x=>x.Name).Select(x=>new FolderItem(x)).ToList();
        if(files.Count==0){report.Text=(English ? "No XML or Excel files found" : "XML / Excel • ვერ მოიძებნა");return;}
        using var dlg=new Form{Text="Google Drive • "+folder.Item.Name,ClientSize=new(640,410),StartPosition=FormStartPosition.CenterParent};
        var list=new ListBox{Dock=DockStyle.Fill,HorizontalScrollbar=true,AccessibleName=(English ? "Drive files" : "Drive ფაილები")};
        var query=new TextBox{Dock=DockStyle.Top,PlaceholderText=(English ? "Search Google Drive" : "ძებნა Google Drive-ში"),AccessibleName=(English ? "Find file" : "ფაილის ძებნა")};
        var ok=new Button{Text=(English ? "Open" : "გახსნა"),Dock=DockStyle.Bottom,Height=34,DialogResult=DialogResult.OK};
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
                throw new IOException((English ? "Drive • Check the file name" : "Drive • შეამოწმეთ ფაილის სახელი"));
            _=Documents.Read<GLGOffice.Invoices.Models.InvoiceType>(stream);
            if(folder.Item.Id!=selected.Folder||!store.Matches(selected))SelectLibrary(new(){Account=drive.Email,Folder=folder.Item.Id,Name=folder.Item.Name});
            var dest=Path.Combine(store.Cache,file);
            if(File.Exists(dest))
            {
                if(!bytes.SequenceEqual(File.ReadAllBytes(dest)))throw new IOException((English ? "The local file differs. Sync the folder first." : "ფაილი განსხვავდება • ჯერ დაასინქრონეთ საქაღალდე"));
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
            report.Text=(English ? "Google OAuth • Confirm sign-in in your browser." : "Google OAuth • ბრაუზერში დაადასტურეთ შესვლა.");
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
        report.Text=list.Count==0?(English ? "Create a folder." : "შექმენით ახალი საქაღალდე."):(English ? "Choose a folder and click Select." : "აირჩიეთ საქაღალდე და დააჭირეთ „არჩევა“.");
    }
    async Task Synchronize(CancellationToken ct)
    {
        if(!store.Matches(selected)||selected.Account!=drive.Email||selected.Folder==null||
            folders.SelectedItem is FolderItem focused&&focused.Item.Id!=selected.Folder)
            throw new InvalidOperationException((English ? "Click Select to confirm the folder." : "დაადასტურეთ საქაღალდე ღილაკით „არჩევა“."));
        if(MessageBox.Show(this,(English ? $"{selected.Account}  •  {selected.Name}\n\nSync invoices, clients, categories and prices both ways?" : $"{selected.Account}  •  {selected.Name}\n\nინვოისები და Clients.xml + Prices.xml ორივე მიმართულებით გადაიცემა. გაგრძელება?"),Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        var remote=drive.Folder(selected.Folder!);
        var progress=new Progress<string>(s=>{if(!IsDisposed&&running!=null)status.Text=s;});
        var folder=selected.Name??selected.Folder!;
        SyncReviewer? resolver=review==null ? null :
            (conflicts,token)=>InvokeAsync(()=>review(this,folder,conflicts),token);
        var results=await Task.Run(()=>store.Sync(remote,progress,ct,resolver),ct);
        report.Text=results.Count==0?(English ? "No changes" : "ცვლილებები არ არის"):string.Join(Environment.NewLine,results);
    }
}
