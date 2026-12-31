using GLGOffice.Invoices.Presentation;
using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Services;

namespace GLGOffice.Invoices.Forms;

partial class MainForm
{
    internal static void VerifyLanguageSwitch(Func<MainForm> factory)
    {
        bool english = L.English;
        using var first = factory();
        using var session = Session(first,"",factory,null);
        first.checking=true;
        first.Show();
        first.appearance.SelectedIndex=1;
        first.Display(Sample(0));
        first.Lock(true);
        first.Status("Demo.xml",false,null,0,null);
        first.language.DropDownItems[english?"ka":"en"]!.PerformClick();
        Application.DoEvents();
        if (session.MainForm is not MainForm next || next==first || english==L.English ||
            next.appearance.SelectedIndex!=1 || next.activeFile!="Demo.xml" || !next.grid.ReadOnly ||
            next.rs.Enabled || !next.fields["CName"].ReadOnly || next.ReadInvoice().Items.Count!=3 ||
            next.buttons[Command.Save].Text!=(english?"შენახვა":"Save") ||
            next.overlays["DateLabel"].Text!=(english?"თარიღი":"Date"))
            throw new InvalidOperationException("Language change lost protected invoice or commands");
        next.Lock(false);
        next.fields["CName"].Text="სახელი";
        next.grid.Rows[1].Cells[3].Value="unfinished";
        next.grid.CurrentCell=next.grid.Rows[1].Cells[3];
        next.Status(null,true,null,14,null);
        next.language.DropDownItems[english?"en":"ka"]!.PerformClick();
        Application.DoEvents();
        if (session.MainForm is not MainForm final || final==next || english!=L.English ||
            final.fields["CName"].Text!="სახელი" || final.grid.ReadOnly || final.grid.CurrentCell?.RowIndex!=1 ||
            Value(final.grid.Rows[1],3)!="unfinished" || !final.pending || !final.warning.Visible ||
            final.appearance.SelectedIndex!=1)
            throw new InvalidOperationException("Language change lost a draft or its invalid row");
    }

    bool checking;
    internal void VerifyEditor()
    {
        checking=true;
        Show();
        var example=Sample(0);
        Display(example);
        Lock(true);
        Status("Invoice-26027.xml",false,null,0,null);
        for(int index=appearance.Items.Count-1;index>=0;index--)
        {
            appearance.SelectedIndex=index;
            PerformLayout();
            Application.DoEvents();
            var value=ReadInvoice();
            if(!grid.ReadOnly || !fields["CName"].ReadOnly || rs.Enabled || date.Enabled || serial.Enabled ||
                value.Number!=example.Number || value.Client.Name!=example.Client.Name ||
                value.Items.Count!=3||value.Items[0].UnitPrice!=3.25m)
                throw new InvalidOperationException("Theme switch changed document or edit protection.");
            foreach(var pair in overlays)
                if(!sheet.ClientRectangle.Contains(pair.Value.Bounds))
                    throw new InvalidOperationException("Outside editor: "+pair.Key);
            if(buttons[Command.Clients].Placement!=ToolStripItemPlacement.Main||buttons[Command.Prices].Placement!=ToolStripItemPlacement.Main)
                throw new InvalidOperationException("Client commands overflow");
            CheckSheet();
            InvoicePage.Export(value,"Invoices-"+theme.Id+".pdf",theme);
            fields["STradeName"].DeselectAll();
            using var image=new Bitmap(Width,Height);
            DrawToBitmap(image,new Rectangle(Point.Empty,Size));
            image.Save("Invoices-"+theme.Id+".png",System.Drawing.Imaging.ImageFormat.Png);
            if(theme==InvoiceTheme.Classic)
            {
                workspace.AutoScrollPosition=new Point(0,sheet.Height);
                CaptureWindow(this,"Payment");
                if(workspace.RectangleToClient(sheet.RectangleToScreen(overlays["Note"].Bounds)).Bottom>workspace.ClientSize.Height)
                    throw new InvalidOperationException("The payment note cannot be reached by scrolling");
                workspace.AutoScrollPosition=Point.Empty;
            }
            if(grid.Bounds.IntersectsWith(overlays["BankTitle"].Bounds))
                throw new InvalidOperationException("Table overlaps payment block.");
        }
        Lock(false);
        if(grid.ReadOnly||fields["CName"].ReadOnly||!grid.Columns[5].ReadOnly)
            throw new InvalidOperationException("Unlock failed.");
        if(!grid.Visible||workspace.Top<bar.Bottom||MainMenuStrip!.Bottom>bar.Top)
            throw new InvalidOperationException("Command bars overlap");
        Status(null,true,null,14,null);
        var languageKey = new Message();
        if (!ProcessCmdKey(ref languageKey,Keys.Alt|Keys.L)) throw new InvalidOperationException("Language shortcut");
        language.CheckAndCapture(this,"Invoices");
        VerifyLookupLayout();
        grid.CurrentCell=grid.Rows[1].Cells[3];
        grid.Focus();grid.BeginEdit(true);
        CaptureWindow(this,"Editing");grid.EndEdit();
        StockChanged(new StockIndex([new Product("212020","მეტალის ბურღი D2.0","ცალი",3.25m,1)]));
        if(!warning.Visible||grid.Rows[0].ErrorText=="")throw new InvalidOperationException("Stock status missing");
        CaptureWindow(this,"Stock");
        StockChanged(new StockIndex([]));
        VerifyOfflineDrive();
        VerifySyncConflicts();
        VerifyRegister();
        VerifyPickers();
        using(var picker=new RegistryDialog("დემო",key=>Icons.Get(key),Classic.AppIcon)){
            picker.Show(this);
            Application.DoEvents();
            picker.Display(new([new("000000001","დემო მარკეტი","შპს","აქტიური"),
                new("000000002","დემო ჯგუფი","სს","აქტიური")],1,2,false));
            Application.DoEvents();
            if(picker.Selection?.TaxId!="000000001")throw new InvalidOperationException("Registry selection");
            CaptureWindow(picker,"Registry");
            picker.Size=picker.MinimumSize;
            Application.DoEvents();CheckButtons(picker);
            picker.UseSelection.PerformClick();
            if(picker.Accepted?.TaxId!="000000001")throw new InvalidOperationException("Registry acceptance");
            picker.Close();
        }
        using(var guide=new KeyboardGuide())
        {
            guide.Show(this);CaptureWindow(guide,"Keyboard");
            var help=guide.Controls.OfType<DataGridView>().Single();
            if(help.DisplayedRowCount(false)<help.RowCount)throw new InvalidOperationException("Keyboard guide is clipped");
            guide.Close();
        }
        var prices=new Pricing.InvoiceDirectory();
        var owner=Guid.NewGuid();
        prices.Clients.Records.Add(new(){Id=owner,Name=example.Client.Name,TaxId=example.Client.TaxId});
        foreach(var item in example.Items)prices.Prices.Records.Add(new(){ClientId=owner,ProductKey="sku:"+item.Article,
            Amount=item.UnitPrice,UpdatedUtc=new DateTime(2026,12,27,10,30,0,DateTimeKind.Utc)});
        bool saved=false;
        using(var editor=PriceDialog(prices,()=>saved=true))
        {
            editor.Show(this);Application.DoEvents();
            var rows=editor.Controls.OfType<DataGridView>().Single();
            if(rows.RowCount!=3)throw new InvalidOperationException("Price list binding");
            rows.CurrentCell=rows.Rows[1].Cells[1];rows.Focus();rows.BeginEdit(true);
            CaptureWindow(editor,"Prices");
            rows.EndEdit();
            editor.Size=editor.MinimumSize;Application.DoEvents();CheckButtons(editor);
            editor.CancelButton!.PerformClick();
            if(saved)throw new InvalidOperationException("Cancel saved price changes");
        }
        Rows([],[]);
        var client=new Services.Customer{Party=new(){Name="Saved"},Addresses=[new(){City="A",Address="B"}],
            Contacts=[new(){Phone="001"}]};
        ApplyClient(client,1,1);
        fields["CName"].Text="Manual";
        var party=ReadInvoice().Client;
        if(party.Name!="Manual"||party.Phone!="001"||party.Address!="B"||client.Party.Name!="Saved")
            throw new InvalidOperationException("Client preset or manual edit failed.");
        Close();
    }

    void CheckSheet()
    {
        CheckTitle(caption);
        if(string.IsNullOrEmpty(modeBadge.AccessibleName)||modeBadge.Text!=modeBadge.AccessibleName||
            modeBadge.Bounds.IntersectsWith(caption.Bounds)||modeBadge.Bounds.IntersectsWith(history.Bounds)||
            (unlock.Visible&&modeBadge.Bounds.IntersectsWith(unlock.Bounds)))
            throw new InvalidOperationException("Invoice state or header bounds");
        var controls=overlays.Where(p=>p.Key!="Rule").ToDictionary(p=>p.Key,p=>p.Value);
        controls.Add("RS",rs);controls.Add("Serial",serial);controls.Add("Items",grid);
        controls.Add("Actions",actions);controls.Add("Sum",sum);
        var seen=new Dictionary<string,Rectangle>();
        foreach(var (key,control) in controls)
        {
            if(!sheet.ClientRectangle.Contains(control.Bounds)||control.Width<=0||control.Height<=0)
                throw new InvalidOperationException($"{theme.Id} {Width} outside sheet: {key} {control.Bounds}");
            foreach(var (other,rect) in seen)
                if(rect.IntersectsWith(control.Bounds))
                    throw new InvalidOperationException($"{theme.Id} {Width} overlap: {key} {control.Bounds} and {other} {rect}");
            seen.Add(key,control.Bounds);
        }
        if(rs.Width<rs.GetPreferredSize(Size.Empty).Width||rs.Height<rs.Font.Height+LogicalToDeviceUnits(8)
            ||rs.AccessibleName!=rs.Text||fields["CTaxId"].Width<TextRenderer.MeasureText("00000000000",fields["CTaxId"].Font).Width)
            throw new InvalidOperationException($"Lookup clipped: {rs.Text} {rs.Size} needs {rs.GetPreferredSize(Size.Empty)}");
        foreach(var strip in new[]{bar,actions})
        {
            var visible=strip.Items.Cast<ToolStripItem>().Where(i=>i.Available).ToList();
            foreach(var item in visible)
            {
                if(item.Placement!=ToolStripItemPlacement.Main)
                    throw new InvalidOperationException($"Toolbar overflow at {Width}: {item.Text} {strip.Width}");
                if(item is ToolStripButton&&string.IsNullOrEmpty(item.AccessibleName))
                    throw new InvalidOperationException("Unnamed tool button");
                if(visible.Any(other=>other!=item&&other.Bounds.IntersectsWith(item.Bounds)))
                    throw new InvalidOperationException($"Toolbar collision at {Width}: {item.Text}");
            }
        }
    }
    void VerifyLookupLayout()
    {
        var normal=Size;
        var regular=rs.Font;
        using var large=new Font(regular.FontFamily,13,FontStyle.Regular);
        foreach(var index in new[]{0,1})
        {
            appearance.SelectedIndex=index;
            Size=normal;workspace.AutoScrollPosition=Point.Empty;
            fields["CTaxId"].Focus();
            if(!SelectNextControl(fields["CTaxId"],true,true,true,false)||!rs.Focused)
                throw new InvalidOperationException("Tab from tax ID did not reach RS.ge");
            CheckSheet();
            if(index==1)CaptureWindow(this,"CompactLookup");
            foreach(int w in new[]{960,900,840,780,754})
            {
                Width=w;Application.DoEvents();
                CheckSheet();
            }
            Size=MinimumSize;Application.DoEvents();
            workspace.ScrollControlIntoView(rs);
            CheckSheet();
            var hit=workspace.RectangleToClient(sheet.RectangleToScreen(rs.Bounds));
            if(workspace.HorizontalScroll.Visible||sheet.Right>workspace.ClientSize.Width||!workspace.ClientRectangle.Contains(hit))
                throw new InvalidOperationException($"Unreachable controls: {theme.Id} viewport {workspace.ClientRectangle} sheet {sheet.Bounds} button {hit}");
            CaptureWindow(this,"Narrow"+theme.Id);
            if(index==0)
            {
                workspace.ScrollControlIntoView(grid);
                CaptureWindow(this,"NarrowItems");
            }
            rs.Font=large;PlaceFields();Application.DoEvents();
            CheckSheet();
            if(index==1)
            {
                workspace.ScrollControlIntoView(rs);
                CaptureWindow(this,"LargeLookup");
            }
            rs.Font=regular;PlaceFields();
        }
        Size=normal;appearance.SelectedIndex=0;workspace.AutoScrollPosition=Point.Empty;Application.DoEvents();
        var position=rs.Bounds;
        string oldName=fields["CName"].Text;
        var service=lookupTaxpayer;
        lookupTaxpayer=async(_,token)=>{await Task.Delay(Timeout.Infinite,token);throw new InvalidOperationException("Uncancelled request");};
        var message=new Message();
        ProcessCmdKey(ref message,Keys.Alt|Keys.R);
        if(rs.Text!=CancelLookupLabel||position!=rs.Bounds)throw new InvalidOperationException("Lookup moved on start");
        CheckSheet();
        CaptureWindow(this,"LookupCancel");
        ProcessCmdKey(ref message,Keys.Alt|Keys.R);
        for(int i=0;i<100&&lookupRequest!=null;i++){Application.DoEvents();Thread.Sleep(5);}
        lookupTaxpayer=service;
        if(lookupRequest!=null||fields["CName"].Text!=oldName||rs.Text!=LookupLabel||position!=rs.Bounds)
            throw new InvalidOperationException("Lookup cancel failed");
        if(!SelectNextControl(rs,true,true,true,false)||!fields["CCity"].Focused)
            throw new InvalidOperationException("Tab from RS.ge did not reach the city");
        var info=new GLGOffice.Clients.TaxpayerInfo(fields["CTaxId"].Text,"შპს დემო მომარაგება","პასიური","შპს",
            "12/23/2026 12:00:00 AM","კი","რეგისტრირებული არ არის","რეგისტრირებული არ არის",null,"არა");
        using(var compare=new TaxpayerDialog(GLGOffice.Clients.TaxpayerReview.ForInvoice(oldName,info),key=>Icons.Get(key),Classic.AppIcon)){
            compare.Show(this);Application.DoEvents();
            if(!compare.Apply.Enabled||compare.Choices.Count!=0)throw new InvalidOperationException("Invoice permits only the name");
            compare.CheckLayout();CaptureWindow(compare,"Lookup");
            compare.Size=compare.MinimumSize;Application.DoEvents();
            compare.CheckLayout(compact:true);CaptureWindow(compare,"LookupSmall");
            compare.Close();
        }
        if(fields["CName"].Text!=oldName)throw new InvalidOperationException("Review must not apply a name on close");
        var original=fields.ToDictionary(f=>f.Key,f=>f.Value.Text);
        lookupTaxpayer=(_,_)=>Task.FromResult(info);
        BeginInvoke(new Action(()=>{
            var dialog=Application.OpenForms.OfType<TaxpayerDialog>().FirstOrDefault(f=>f.Visible);
            if(dialog==null)return;
            if(dialog.Apply.Enabled)dialog.Apply.PerformClick();
            else dialog.DialogResult=DialogResult.Cancel;
        }));
        try{
            if(!FetchTaxpayer().IsCompletedSuccessfully||fields["CName"].Text!=info.FullName||
                original.Any(f=>f.Key!="CName"&&fields[f.Key].Text!=f.Value))
                throw new InvalidOperationException("Use name must change only the current invoice's client name");
        }finally{lookupTaxpayer=service;fields["CName"].Text=oldName;}
        workspace.AutoScrollPosition=Point.Empty;
    }

    static InvoiceType Sample(int i){
        string[] names=["სატესტო კლიენტი","დემო მარკეტი","დემო სერვისი","საბითუმო ცენტრი"];
        int client=i%4;
        return new InvoiceType{Date=new DateTime(2026,12,27).AddDays(-i*3),Number=(26027-i).ToString(),
            Supplier=new(){TradeName="G.L.G. Company",Name="შპს დემო კომპანია",TaxId="000000001",City="თბილისი",Address="მაგალითის ქ. 5",Phone="+995 555 01 00 01"},
            Client=new(){Name=names[client],TaxId="0000000"+(21+client),City="თბილისი",Address="სატესტო ქ. 12",Phone="+995 555 01 00 02"},
            BankDetails=new(){Bank="სატესტო ბანკი",BankCode="DEMO",Account="GE00DEMO00000000000000"},
            Note="გთხოვთ, თანხა ჩარიცხოთ მითითებულ ანგარიშზე.",
            Items=[new(){Article=i%3==0?"212020":"212030",Name=i%3==0?"მეტალის ბურღი D2.0":"მეტალის ბურღი D3.0",Unit="ცალი",Quantity=i+2,UnitPrice=3.25m},
                new(){Article="002154",Name="ქანჩის გასაღები 14 მმ",Unit="ცალი",Quantity=i%5+1,UnitPrice=12.50m},
                new(){Article="304012",Name="საზომი ლენტი 5 მ",Unit="ცალი",Quantity=3,UnitPrice=7.80m}]};
    }
    // A label can shrink to its default bounds when its font changes during
    // docking. A collision test alone cannot detect that lost space.
    static void CheckTitle(Label title)
    {
        var header=title.Parent!;
        int limit=header.Controls.Cast<Control>().Where(x=>x.Visible&&x.Dock==DockStyle.Right)
            .Select(x=>x.Left).DefaultIfEmpty(header.ClientSize.Width-header.Padding.Right).Min();
        if(title.Right!=limit||title.Height<title.Font.Height||title.Width<=0)
            throw new InvalidOperationException($"Title does not fill its pane: {title.Bounds}, right edge {limit}");
        var size=TextRenderer.MeasureText(title.Text,title.Font,Size.Empty,TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
        if(header.Width>=header.LogicalToDeviceUnits(800)&&size.Width>title.Width)
            throw new InvalidOperationException($"Sample title clipped: {title.Text} needs {size.Width} of {title.Width}");
    }

    static void CheckButtons(Control parent)
    {
        foreach(Control c in parent.Controls)
        {
            if(!c.Visible)continue;
            if(parent is PaneHeader&&c is Label {Dock:DockStyle.Fill} title)CheckTitle(title);
            if(c is Button button)
            {
                int label=TextRenderer.MeasureText(button.Text,button.Font,Size.Empty,
                    TextFormatFlags.SingleLine|TextFormatFlags.NoPadding).Width;
                if(!parent.ClientRectangle.Contains(button.Bounds)||button.Width<label+(button.Image?.Width??0)+6||
                   button.Height<button.Font.Height+4||string.IsNullOrWhiteSpace(button.AccessibleName))
                    throw new InvalidOperationException($"Button clipped or unnamed: {button.Text} {button.Bounds} in {parent.ClientRectangle}");
                foreach(Control other in parent.Controls)
                    if(other!=button&&other.Visible&&button.Bounds.IntersectsWith(other.Bounds))
                        throw new InvalidOperationException($"Button collision: {button.Text} with {other.GetType().Name}");
            }
            if(c.HasChildren&&c is not (DataGridView or ToolStrip))CheckButtons(c);
        }
    }
    static void CaptureWindow(Form form,string key){
        Application.DoEvents();form.Refresh();CheckButtons(form);
        using var image=new Bitmap(form.Width,form.Height);
        form.DrawToBitmap(image,new Rectangle(Point.Empty,form.Size));
        image.Save("Invoices-"+key+".png",System.Drawing.Imaging.ImageFormat.Png);
    }
    void VerifyPickers()
    {
        Product[] catalog=[
            new("212020","მეტალის ბურღი D2.0","ცალი",3.25m,1,"Imported  •  24"),
            new("212020","ხის ბურღი D2.0","ცალი",2.85m,43,"Domestic  •  58"),
            new("002154","ქანჩის გასაღები 14 მმ","ცალი",12.50m,7,"Imported  •  28"),
            new("304012","საზომი ლენტი 5 მ","ცალი",7.80m,0,"Berdia  •  48"),
            new("302081","საზომი ლენტი 10 მ","ცალი",13.20m,null,"SpareParts  •  18"),
            new("002176","ქანჩის გასაღები 17 მმ","ცალი",15.00m,14,"Imported  •  29")];
        using(var picker=new ProductPicker(catalog,true)){
            picker.Show(this);Application.DoEvents();
            picker.Toggle(0);picker.Query.Text="002154";picker.Toggle(0);picker.Query.Clear();
            if(!picker.Choice.SequenceEqual(new[]{catalog[0],catalog[2]}))throw new InvalidOperationException("Product search lost the checked rows");
            CaptureWindow(picker,"Products");
            picker.Size=picker.MinimumSize;Application.DoEvents();CheckButtons(picker);
            picker.OnlyMarked=true;
            if(picker.Table.RowCount!=2)throw new InvalidOperationException("Checked set filter");
            CaptureWindow(picker,"Marked");
            picker.Toggle(0);
            if(picker.Choice.Single()!=catalog[2]||picker.Table.RowCount!=1)throw new InvalidOperationException("Removing a checked row");
            picker.Close();
        }
        using(var picker=new ProductPicker(catalog.Take(2),false)){
            picker.Show(this);Application.DoEvents();
            picker.Table.CurrentCell=picker.Table.Rows[1].Cells[0];
            if(picker.Choice.Single()!=catalog[1])throw new InvalidOperationException("Shared SKU lost identity");
            CaptureWindow(picker,"Variants");
            picker.Size=picker.MinimumSize;Application.DoEvents();CheckButtons(picker);picker.Close();
        }
        var clients=Enumerable.Range(0,4).Select(i=>new Customer{Party=Sample(i).Client,Prices=[new Price{Key="212020",Amount=3.25m}]}).ToList();
        clients[0].Addresses.Add(new(){Label="საწყობი",Address="მაგალითის ქ. 15",City="ბათუმი"});
        clients[0].Contacts.Add(new(){Label="ოფისი",Person="ნინო",Phone="+995 555 01 00 03",Email="office@example.org"});
        using(var picker=new CustomerPicker(clients)){
            picker.Show(this);Application.DoEvents();
            picker.Addresses.SelectedIndex=picker.Contacts.SelectedIndex=1;
            CaptureWindow(picker,"Clients");
            picker.Size=picker.MinimumSize;Application.DoEvents();CheckButtons(picker);
            picker.Query.Text="absent";
            if(picker.Selected!=null||picker.Contacts.Items.Count>0)throw new InvalidOperationException("Empty client search");
            picker.Close();
        }
    }
    void VerifyOfflineDrive()
    {
        if(buttons[Command.Cloud].Text!="Google Drive"||!buttons[Command.Cloud].ToolTipText!.Contains("Google Drive"))
            throw new InvalidOperationException("Sync provider must be identifiable on the toolbar");
        var temp=Directory.CreateTempSubdirectory();
        Exception? failure=null;
        bool shown=false;
        try{
            BeginInvoke(new Action(()=>{
                var dialog=Application.OpenForms.Cast<Form>().Single(f=>f.Visible&&f.Text=="GLGOffice • Google Drive");
                try{
                    shown=true;
                    Application.DoEvents();
                    var commands=dialog.Controls.OfType<TableLayoutPanel>().Single().Controls.OfType<ToolStrip>().First(c=>c is not StatusStrip);
                    if(commands.Items.Count!=6||!commands.Items[0].Enabled||commands.Items[3].Enabled
                        ||commands.Items.Cast<ToolStripItem>().Any(b=>string.IsNullOrEmpty(b.AccessibleName)||b.Image==null))
                        throw new InvalidOperationException("Offline Drive commands");
                    CaptureWindow(dialog,"Drive");
                    dialog.Size=dialog.MinimumSize;Application.DoEvents();
                    if(commands.Items.Cast<ToolStripItem>().Any(b=>b.Placement!=ToolStripItemPlacement.Main))
                        throw new InvalidOperationException("Drive toolbar overflow");
                }catch(Exception e){failure=e;}
                finally{dialog.Close();}
            }));
            Manage(new Workspace(temp.FullName));
            if(!shown||failure!=null)throw new InvalidOperationException("Offline Drive dialog",failure);
        }finally{temp.Delete(true);}
    }

    void VerifyRegister(){
        var temp=Directory.CreateTempSubdirectory("Invoices-");
        try{
            for(int i=0;i<17;i++)Documents.Write(Path.Combine(temp.FullName,"Invoice-"+(26027-i)+".xml"),Sample(i));
            File.WriteAllText(Path.Combine(temp.FullName,"incomplete.xml"),"<invalid/>");
            using var form=new RegisterForm(new RegisterPresenter(temp.FullName,CurrentClient(),false,null));
            form.Show(this);
            for(int i=0;i<600&&!form.Ready;i++){Application.DoEvents();Thread.Sleep(10);}
            if(form.Results.RowCount!=17||form.Lines.RowCount!=3)throw new InvalidOperationException("Register preview");
            form.Results.Focus();CaptureWindow(form,"Register");
            form.Mine.Checked=true;
            if(form.Results.RowCount!=5)throw new InvalidOperationException("Customer history");
            CaptureWindow(form,"History");
            form.Mine.Checked=false;
            form.Search.Focus();form.Search.Text="212020";
            if(form.Results.RowCount!=6)throw new InvalidOperationException("SKU search");
            CaptureWindow(form,"Search");
            form.Search.Text="absent";
            if(form.Selected!=null||form.Lines.RowCount!=0)throw new InvalidOperationException("Stale record");
            CaptureWindow(form,"Empty");
            form.Search.Clear();
            form.From.Value=Sample(4).Date;form.From.Checked=true;
            form.Until.Value=Sample(1).Date;form.Until.Checked=true;
            if(form.Results.RowCount!=4)throw new InvalidOperationException("Calendar interval");
            form.Size=form.MinimumSize;CaptureWindow(form,"Small");
            form.Close();
        }finally{temp.Delete(true);}
    }
}
