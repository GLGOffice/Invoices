using GLGOffice.Invoices.Pricing;
using GLGOffice.Invoices.Services;
using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Presentation;
using System.Globalization;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
static void Test(bool ok, string title)
{
    if (!ok)
        throw new Exception(title);
    Console.WriteLine("PASS " + title);
}

var temp = Directory.CreateTempSubdirectory();
try
{
    {
        var db=new InvoiceDirectory();
        var now=DateTime.UtcNow;
        var id=Guid.NewGuid();
        db.Clients.Records.Add(new(){Id=id,Name="Demo",UpdatedUtc=now});
        void Assert(bool value,string title)=>Test(value,title);
        void Reject(Action action,string title){try{action();}catch(Exception){Test(true,title);return;}throw new Exception(title);}
    db.Prices.Records.Add(new(){ClientId=id,ProductKey="sku:001",Amount=3.20m,UpdatedUtc=now});
    var bytes=InvoiceDirectory.Encode(db.Prices);
    var old=System.Text.Encoding.UTF8.GetString(bytes).Replace("invoices:prices","clients:prices");
    var other=new InvoiceDirectory{Prices=InvoiceDirectory.Parse<PriceList>(System.Text.Encoding.UTF8.GetBytes(old))};
    Test(other.Prices.Records.Single().ClientId==id&&old.Contains("clients:prices"),"Legacy price namespace migration");
    other.Prices.Records[0].Amount=0;other.Prices.Records[0].UpdatedUtc=now.AddMinutes(1);
    db.Merge(other);Assert(db.Prices.Records.Single().Amount==0,"Newest price wins");
    var priceFolder=temp.CreateSubdirectory("prices-edit").FullName;
    db.Save(priceFolder);
    var editing=InvoiceDirectory.Read(priceFolder);
    var concurrent=InvoiceDirectory.Read(priceFolder);
    concurrent.Prices.Records.Single().Amount=19;
    concurrent.Save(priceFolder);
    editing.Prices.Records.Single().Amount=25;
    editing.Clients.Records.Single().Name="Pending";
    Reject(()=>editing.Save(priceFolder),"Refuse a stale price edit");
    var stored=InvoiceDirectory.Read(priceFolder);
    Test(stored.Prices.Records.Single().Amount==19&&stored.Clients.Records.Single().Name=="Demo"&&editing.Prices.Records.Single().Amount==25,
        "Reject the whole conflicting price edit before writing clients");
    var directory=GLGOffice.Clients.DirectoryStore.Read(priceFolder);
    directory.Clients.Records.Single().City="Updated independently";
    directory.Save(priceFolder);
    stored.Prices.Records.Single().Amount=12;
    stored.Save(priceFolder);
    Test(InvoiceDirectory.Read(priceFolder).Clients.Records.Single().City=="Updated independently","Editing a price preserves concurrent client changes");
    db.Prices.Records.Add(db.Prices.Records[0]);Reject(db.Validate,"Duplicate price");db.Prices.Records.RemoveAt(1);
    db.Prices.Records[0].Amount=1.111m;Reject(db.Validate,"Reject excess precision");
    db.Prices.Records[0].Amount=-1;Reject(db.Validate,"Reject negative");
    db.Prices.Records[0].Amount=2;db.Prices.Records[0].ClientId=Guid.NewGuid();Reject(db.Validate,"Reject orphan");
    }
    using var asset = Documents.Asset("Assets.Defaults.xml");
    var profile = Documents.Read<Profile>(asset);
    Test(profile.Supplier.TradeName == "GLGOffice" && profile.BankDetails.Account == "", "Embedded seller and bank");
    profile.BankDetails=new(){Bank="Test Bank",BankCode="TEST",Account="DEMO"};
    string path = Path.Combine(temp.FullName, "example.xml");
    if(args.Length>0){var sample=new InvoiceType{Date=new DateTime(2026,12,19),Number="25002",Supplier=profile.Supplier,Client=new(){Name="სატესტო კლიენტი"},BankDetails=profile.BankDetails,Note=profile.Note,Items=[new(){Article="212020",Name="მეტალის ბურღი D2.0",Quantity=2,UnitPrice=3}]}; InvoicePage.Export(sample,args[0]);InvoicePage.Export(sample,Path.ChangeExtension(args[0],"compact.pdf"),InvoiceTheme.Compact);Documents.Write(Path.ChangeExtension(args[0],"xml"),sample);sample.Items=Enumerable.Repeat(sample.Items[0],35).ToList(); InvoicePage.Export(sample,Path.Combine(temp.FullName,"multi.pdf"));Test(InvoicePage.Count(sample)==3,"PDF pagination");}
    var seller = profile.Supplier;
    seller.Name = "გამყიდველი & კომპანია";
    var bill = new InvoiceType
    {
        Supplier = seller,
        Client = new()
        {
            Name = "კლიენტი",
            TaxId = "001234567",
            TradeName = "New"
        },
        Number = "26003",
        Date = new DateTime(2026, 12, 19),
        BankDetails = profile.BankDetails,
        Note = "ზედა\nქვედა",
        Items = [new()
        {
            Name = "პროდუქცია",
            Article = "002",
            Quantity = 1.25m,
            UnitPrice = 9.99m
        }, new()
        {
            Name = "უფასო",
            Quantity = 1,
            UnitPrice = 0
        }

        ]
    };
    foreach(var theme in InvoiceTheme.All)
    {
        var slots=theme.Fields(bill,600).ToList();
        Test(slots.Select(x=>x.Key).Distinct().Count()==slots.Count && slots.Count(x=>x.Editable)==18,theme.Id+" overlay bindings");
        Test(slots.All(x=>x.X>=0&&x.Y>=0&&x.X+x.W<=812&&x.Y+x.H<=1132),theme.Id+" page bounds");
        Test(!slots.Any(a=>slots.Any(b=>a.Key!=b.Key&&a.Key!="Rule"&&b.Key!="Rule"&&a.X<b.X+b.W&&b.X<a.X+a.W&&a.Y<b.Y+b.H&&b.Y<a.Y+a.H)),theme.Id+" disjoint fields");
        var rule=slots.Single(x=>x.Key=="Rule");
        var logo=slots.Single(x=>x.Key=="Logo");
        Test(rule.X+rule.W>=logo.X && rule.X+rule.W<=logo.X+3 &&
            Math.Abs(rule.Y-(logo.Y+1210d/2420*logo.H))<0.5,theme.Id+" logo connection");
        var many=new InvoiceType{Items=Enumerable.Repeat(bill.Items[0],theme.RowsPerPage+1).ToList()};
        Test(InvoicePage.Count(many,theme)==2 && InvoicePage.Layout(many,1,theme).All(m=>m.Y+m.H<=1132),theme.Id+" pagination");
    }
    Documents.Write(path, bill);
    var copy = Documents.Load<InvoiceType>(path);
    Test(copy.Supplier.Name == seller.Name && copy.Note == bill.Note && copy.Client.TaxId == "001234567" && copy.Items.Count == 2 && copy.Items[0].Quantity == 1.25m, "XML v1 round trip");
    Test(copy.Items.Sum(x => x.Quantity * x.UnitPrice) == 12.4875m, "Decimal total");
    {
        var fractional=Documents.Load<InvoiceType>(path);
        fractional.Items=[new(){Name="A",Quantity=.5m,UnitPrice=.01m},new(){Name="B",Quantity=.5m,UnitPrice=.01m}];
        Test(InvoiceAmounts.Total(fractional)==.01m&&InvoiceAmounts.Line(1234.5m)=="1,234.50","Invoice rounds once and preserves ordinary two-place formatting");
        foreach(var theme in new[]{InvoiceTheme.Classic,InvoiceTheme.Compact})
        {
            var marks=InvoicePage.Layout(fractional,0,theme);
            Test(marks.Count(m=>m.Text=="0.005 ₾")==2&&marks.Last(m=>m.Text.EndsWith("₾")).Text=="0.01 ₾",
                "Fractional line amounts explain the printed invoice total");
        }
        fractional.Items.RemoveAt(1);
        var row=new ArchivedInvoice(path,fractional,"revision");
        Test(row.Amount*2==.02m&&row.Amount.ToString("N2")==.005m.ToString("N2"),"Register sums payable invoice totals at the same precision as print");
    }
    await SyncChecks.Run(temp.FullName,path,Test);
    var migration=new Workspace(Path.Combine(temp.FullName,"legacy"));
    migration.Select();
    var legacy=new ClientBook();legacy.Remember(copy,DateTime.UtcNow);Documents.Write(migration.Sidecar,legacy);
    migration.Select();
    Test(File.Exists(migration.PriceFile)&&migration.Book.Clients.Count==1&&Directory.GetFiles(Path.Combine(migration.Root,"Backups")).Length==1,"Temporary sidecar upgrade and backup");
    var first=new Workspace(Path.Combine(temp.FullName,"a"));first.Select("a","folder");
    var second=new Workspace(Path.Combine(temp.FullName,"b"));second.Select("a","folder");
    var remote=new FakeFolder();
    var filename="Invoice-1.xml";
    var one=Path.Combine(first.Cache,filename);
    var two=Path.Combine(second.Cache,filename);
    var pr=new Progress<string>();
    Documents.Write(one,copy);first.Remember(copy);if(args.Length>0)File.Copy(first.Sidecar,Path.ChangeExtension(args[0],"clients.xml"),true);
    var categoryId=Guid.NewGuid();
    first.DirectoryData.Categories.Records.Add(new(){Id=categoryId,Label="Wholesale",UpdatedUtc=DateTime.UtcNow});
    var account=first.DirectoryData.Clients.Records.Single();
    account.CategoryIds.Add(categoryId);
    account.Phones.Add(new(){Label="Main",Value="+995555123456",IsPrimary=true});
    account.UpdatedUtc=DateTime.UtcNow.AddSeconds(1);
    first.DirectoryData.Save(first.Cache);
    await first.Sync(remote,pr,default);
    Test(remote.Files.Count==4 && remote.Files.ContainsKey("Clients.Categories.xml") && remote.Files.ContainsKey("Prices.xml") && remote.Files.ContainsKey("Clients.xml"),"Invoice and sidecar upload");
    await second.Sync(remote,pr,default);
    Test(second.DirectoryData.Categories.Records.Single().Id==categoryId&&second.Book.Clients.Single().Party.Phone=="+995555123456","Shared categories and primary contacts");
    Test(File.Exists(two)&&second.Book.Clients.Count==1,"Fresh device download");
    Test(second.Priced(new Product("002","x","",55),copy.Client).Price==9.99m,"Customer SKU override");
    var priced=second.PricedCatalog([new("002","x","",55),new("unsaved","y","",7),new("002","x","",40)],copy.Client);
    Test(priced.Select(p=>p.Price).SequenceEqual(new decimal[]{9.99m,7m,9.99m}),"Catalog pricing preserves row order, overrides and fallback");
    Test(second.Priced(new Product("002","x","",55),new PartyType{Name="other"}).Price==55,"Customer isolation");
    Test((await second.Sync(remote,pr,default)).Count==0,"Idempotent second sync");
    var validSidecar=remote.Files["Clients.xml"];
    remote.Files["Clients.xml"]=System.Text.Encoding.UTF8.GetBytes("<Clients xmlns='urn:glgoffice:clients:temporary:v1'><Client /></Clients>");
    var rejectedSidecar=await second.Sync(remote,pr,default);
    Test(rejectedSidecar.Any(m=>m.StartsWith("! Clients.xml")) && second.Book.Clients.Count==1,"Invalid sidecar is isolated");
    remote.Files["Clients.xml"]=validSidecar;
    copy.Note="remote edit";Documents.Write(two,copy);
    await second.Sync(remote,pr,default);await first.Sync(remote,pr,default);
    Test(Documents.Load<InvoiceType>(one).Note=="remote edit","Remote changes pulled");
    copy.Note="local";Documents.Write(one,copy);
    copy.Note="remote";Documents.Write(two,copy);
    await second.Sync(remote,pr,default);
    var result=await first.Sync(remote,pr,default);
    Test(result.Any(x=>x.Contains("Conflict"))&&Documents.Load<InvoiceType>(one).Note=="local","Conflict retains local");
    Test(Directory.GetFiles(Path.Combine(first.Root,"Conflicts")).Length==1,"Conflict keeps remote");
    copy.Items[0].UnitPrice=12.4m;second.Remember(copy);
    copy.Client=new(){Name="New client"};first.Remember(copy);
    await second.Sync(remote,pr,default);await first.Sync(remote,pr,default);
    Test(first.Book.Clients.Count==2 && first.Book.Clients.Any(c=>c.Prices.Any(p=>p.Amount==12.4m)),"Concurrent clients merged");
    remote.Files["../unsafe.xml"]=remote.Files[filename];
    remote.Files["bad.xml"]=[1,2,3];
    await second.Sync(remote,pr,default);
    Test(!File.Exists(Path.Combine(second.Root,"unsafe.xml"))&&!File.Exists(Path.Combine(second.Cache,"bad.xml")),"Unsafe and invalid files skipped");
    try{await first.Sync(remote,pr,new CancellationToken(true));throw new Exception("Cancellation ignored");}
    catch(OperationCanceledException){Test(true,"Sync cancelled");}
    first.Select("other","folder");
    Test(first.Book.Clients.Count==0&&!File.Exists(Path.Combine(first.Cache,filename)),"Separate account cache");
    first.Import(path);
    Test(File.Exists(Path.Combine(first.Cache,"example.xml")) && first.Book.Clients.Count==1,"Existing invoice import");
    var xml = File.ReadAllText(path);
    foreach (var invalid in new[]
    {
        xml.Replace("9.99", "9.999"),
        xml.Replace("invoices:v1", "invoices:v2"),
        xml.Replace("<Items>", "<Extra/><Items>"),
        xml.Replace("1.25", "0"),
        "<!DOCTYPE x>" + xml
    }

    )
    {
        bool rejected = false;
        try
        {
            using var data = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(invalid));
            Documents.Read<InvoiceType>(data);
        }
        catch (Exception)
        {
            rejected = true;
        }

        Test(rejected, "Reject invalid XML");
    }

    bill.Items[0].UnitPrice = 9.999m;
    try
    {
        Documents.Write(path, bill);
    }
    catch (InvalidDataException)
    {
    }

    Test(File.ReadAllText(path) == xml, "Failed export preserves invoice");
    Test(Documents.Serial(temp.FullName, bill.Date) == "26001", "First serial");
    var dir = temp.CreateSubdirectory("2026");
    foreach (var file in new[]
    {
        "one.PDF",
        "two.pdf",
        "three.xml"
    }

    )
        File.WriteAllText(Path.Combine(dir.FullName, file), "");
    Test(Documents.Serial(temp.FullName, bill.Date) == "26003", "PDF count");
    var view = new TestView
    {
        Target = path
    };
    var presenter = new InvoicePresenter(view,temp.FullName,new XmlInvoices(),new ExcelAddon());
    presenter.Start();
    view.Send(Command.Pick);
    Test(view.Dirty && view.Selection.Length == 3 && view.Bill.Items.Count == 3, "Presenter multi-add");
    view.Bill.Supplier.Name = "New seller";
    view.Bill.Number = "01001";view.Bill.BankDetails=profile.BankDetails;
    view.Bill.Client.Name = "Client";
    view.Modify();
    view.Send(Command.SaveAs);
    Test(!view.Dirty && Documents.Load<InvoiceType>(path).Supplier.Name == "New seller", "Presenter export");
    {
        var original=File.ReadAllBytes(path);
        var oldStock=Path.Combine(temp.FullName,"old-stock.xml");
        File.WriteAllText(oldStock,"<Inventory version='0.1'/>");
        view.Target=oldStock;view.LastError=null;view.Modify();view.Send(Command.SaveAs);
        Test(File.ReadAllText(oldStock)=="<Inventory version='0.1'/>"&&view.LastError!=null&&view.Dirty&&view.ActiveFile==path,
            "Save As cannot overwrite an inventory file or change the active invoice");
        var saved=Path.Combine(temp.FullName,"saved-separately.xml");
        view.Target=saved;view.LastError=null;
        using(var blocked=File.Open(Path.Combine(view.Folder,".clients.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None))
            view.Send(Command.SaveAs);
        Test(!view.Dirty&&view.ActiveFile==saved&&File.Exists(saved)&&view.LastError?.Contains("Prices.xml")==true,
            "A failed sidecar write reports partial success and keeps the saved invoice active");
        view.LastError=null;view.Bill.Number="01009";view.Modify();view.Send(Command.Save);
        Test(view.LastError==null&&!view.Dirty&&Documents.Load<InvoiceType>(saved).Number=="01009"&&File.ReadAllBytes(path).SequenceEqual(original),
            "Retry after sidecar failure saves to the new file only");
        File.Delete(saved);view.Modify();view.Send(Command.Save);
        Test(view.Dirty&&view.LastError!=null&&!File.Exists(saved),"Deleted invoices require Save As");
        view.LastError=null;view.Target=path;view.Send(Command.Open);view.Send(Command.EditInvoice);
    }
    view.Send(Command.Profile);
    view.Send(Command.New);
    Test(view.Bill.Supplier.Name == "New seller" && view.Bill.Client.Name == "" && view.Bill.Items.Count == 0, "Reusable seller profile");
    view.Send(Command.Open);
    Test(view.LastError == null && view.Bill.Items.Count == 3 && view.Bill.Number == "01001", "Presenter reopen");
    view.Answer=false;view.Send(Command.EditInvoice);view.Send(Command.Add);Test(view.Locked&&view.Bill.Items.Count==3,"Edit refusal blocks changes");view.Answer=true;view.Send(Command.EditInvoice);Test(!view.Locked,"Explicit unlock");
    File.WriteAllText(path, "<Invalid/>");
    view.Send(Command.Open);
    Test(view.LastError != null && view.Bill.Number == "01001", "Invalid import retains current invoice");
    {
        var archive=Path.Combine(view.Folder,"Invoice-01001.xml");
        var original=view.Bill;
        Documents.Write(archive,original);
        var sourceBytes=File.ReadAllBytes(archive);
        var another=Documents.Load<InvoiceType>(archive);
        another.Client.Name="Other client";another.Client.TaxId="000000001";another.Number="01002";
        another.Date=another.Date.AddDays(-1);
        bool collision=false;
        try{new XmlInvoices().Create(archive,another);}catch(IOException){collision=true;}
        Test(collision&&File.ReadAllBytes(archive).SequenceEqual(sourceBytes),"Storage create refuses a colliding filename");
        Documents.Write(Path.Combine(view.Folder,"other.xml"),another);
        string malformed=Path.Combine(view.Folder,"damaged.xml");
        File.WriteAllText(malformed,"<invalid/>");
        var register=new RegisterPresenter(view.Folder,original.Client,true,archive);
        var entries=register.Scan(CancellationToken.None);
        Test(entries.Entries.Count==2&&entries.Skipped.Count==1&&entries.Skipped[0].StartsWith("damaged.xml"),
            "Register excludes sidecars and reports damaged files");
        var found=register.Filter(entries.Entries,"",true,original.Date,original.Date);
        Test(found.Length==1&&found[0].Bill.Number=="01001"&&register.History,"Inclusive register interval and client history");
        Test(register.Filter(entries.Entries,"000000001",false,null,null).Single().Bill.Number=="01002"&&
            register.Filter(entries.Entries,original.Items[0].Article!,false,null,null).Length==2,"Search by tax ID and SKU");
        Test(register.Filter(entries.Entries,"",false,null,null,0,false)[0].Bill.Number=="01002","Register date ordering");
        view.Choice=new(found[0],false);view.LastError=null;view.Send(Command.Register);
        Test(view.Locked&&!view.Dirty&&view.LastError==null&&view.Bill.Number=="01001","Register opens read-only");
        view.Choice=new(found[0],true);view.Send(Command.CustomerHistory);
        Test(!view.Locked&&view.Dirty&&view.Bill.Date==DateTime.Today&&view.Bill.Number==""&&
            view.Bill.Items[0].UnitPrice==original.Items[0].UnitPrice&&view.Bill.BankDetails.Bank==original.BankDetails.Bank,
            "Repeat as a fresh draft retaining prices and bank");
        var oldView=view;
        view=new TestView{Bill=oldView.Bill,Target=oldView.Target,Folder=oldView.Folder,
            Choice=oldView.Choice,Dirty=oldView.Dirty,Answer=false};
        presenter.Attach(view);
        oldView.Send(Command.New);
        Test(!presenter.MayClose()&&ReferenceEquals(oldView.Bill,view.Bill)&&view.Dirty,
            "Changing UI detaches the old view and preserves the unsaved copy");
        view.Send(Command.Register);
        Test(view.Dirty&&view.Bill.Number=="","Declining to discard preserves previous draft");
        view.Answer=true;
        view.Bill.Number="01003";view.Target=archive;view.Send(Command.Save);
        Test(view.Dirty&&view.LastError!=null&&File.ReadAllBytes(archive).SequenceEqual(sourceBytes),"Copy cannot replace its source");
        view.Target=Path.Combine(view.Folder,"copy.xml");view.LastError=null;view.Send(Command.Save);
        Test(!view.Dirty&&view.LastError==null&&File.Exists(view.Target)&&File.ReadAllBytes(archive).SequenceEqual(sourceBytes),"Save new XML separately");
        view.Selection=[0,2];view.Send(Command.DuplicateRows);
        Test(view.Selection.SequenceEqual([3,4])&&view.Bill.Items.Count==5&&
            !ReferenceEquals(view.Bill.Items[0],view.Bill.Items[3])&&view.Bill.Items[4].Name==original.Items[2].Name,"Duplicate selected rows in order");
        File.WriteAllText(archive,"<changed/>");view.Send(Command.Register);
        Test(view.LastError!=null&&view.Bill.Number=="01003","Refuse stale register choice");
    }
    var products = Warehouse.Read(Path.Combine(AppContext.BaseDirectory, "fixture.xlsx"));
    Test(products.Count == 14 && products.Count(p=>p.Code=="001")==8 && products[0].Code == "001" && products[0].Price == 2.75m, "Seven warehouse tables retain all variants");
    var workbook=Path.Combine(AppContext.BaseDirectory,"fixture.xlsx");
    var originalBytes=File.ReadAllBytes(workbook);
    using(var readOnly=File.Open(workbook,FileMode.Open,FileAccess.Read,FileShare.Read))
        Test(Warehouse.Read(workbook).All(x=>x.Available==null)&&originalBytes.SequenceEqual(File.ReadAllBytes(workbook)),
            "Legacy workbook is read-only and missing quantities stay unknown");
    var stock=new StockIndex([new("001","A","kg",2,3),new("001","B","kg",4,10),new("002","C","kg",0)]);
    var extreme=new StockIndex([new("1","Demo","kg",0,decimal.MaxValue)]);
    Test(extreme.Warnings([new(){Article="1",Quantity=decimal.MaxValue},new(){Article="1",Quantity=1}]).Count==2,
        "Extreme combined quantities warn instead of crashing the stock preview");
    var warnings=stock.Warnings([new(){Article="001",Name="A",Unit="kg",Quantity=2},
        new(){Article="001",Name="B",Unit="kg",Quantity=10},
        new(){Article="001",Name="A",Unit="kg",Quantity=2},new(){Article="002",Name="C",Quantity=5}]);
    Test(warnings.Count==2&&warnings.ContainsKey(0)&&warnings.ContainsKey(2),"Aggregate demand by variant, skip unknown stock");
    Test(stock.PriceKey("001","A","kg")!=stock.PriceKey("001","B","kg"),"Separate variant prices");
    Test(stock.Warnings([new(){Article="001",Name="?",Quantity=1}]).Count==1,"Unresolved variant warning");
    foreach (var(c, expected)in new[]
    {
        (Command.Top, "BCEAD"),
        (Command.Bottom, "ADBCE"),
        (Command.Up, "BCAED"),
        (Command.Down, "ADBCE"),
        (Command.Desc, "EDCBA"),
        (Command.Asc, "ABCDE"),
        (Command.Delete, "AD")
    }

    )
    {
        var items = "ABCDE".Select(x => new ItemType { Name = x.ToString() }).ToList();
        var selected = InvoicePresenter.Reorder(items, [1, 2, 4], c, 1);
        Test(string.Concat(items.Select(i => i.Name)) == expected && (c == Command.Delete || string.Concat(selected.Select(i => items[i].Name).Order()) == "BCE"), c.ToString());
    }
}
finally
{
    temp.Delete(true);
}
