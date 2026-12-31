using GLGOffice.Invoices.Pricing;
using GLGOffice.Clients;
using System.Security.Cryptography;
using GLGOffice.Invoices.Models;
namespace GLGOffice.Invoices.Services;
public partial class Workspace(string home)
{
    public string? DriveInvoice {get;set;}
    public List<Product>? DriveProducts {get;set;}
    public string? DriveCatalogName {get;set;}
    public string Root {get;private set;}=Path.Combine(home,"Local");
    public string Cache=>Path.Combine(Root,"Invoices");
    public string Sidecar=>Path.Combine(Cache,"Clients.xml");
    public string CategoriesFile=>Path.Combine(Cache,DirectoryStore.CategoryFile);
    public string PriceFile=>Path.Combine(Cache,"Prices.xml");
    public InvoiceDirectory DirectoryData {get;private set;}=new();
    public ClientBook Book=>Project(DirectoryData);
    public void Reload()=>DirectoryData=InvoiceDirectory.Read(Cache);
    static ClientBook Project(InvoiceDirectory store)
    {
        var prices=store.Prices.Records.ToLookup(x=>x.ClientId);
        return new(){Clients=store.Clients.Records.Where(x=>!x.Archived).Select(c=>new Customer{
            Party=new(){Name=c.Name,TaxId=c.TaxId,TradeName=c.TradeName,Phone=c.Phones.Find(p=>p.IsPrimary)?.Value??c.Phone,Address=c.Locations.Find(a=>a.IsPrimary)?.Value??c.Address,City=c.Locations.Find(a=>a.IsPrimary)?.City??c.City},
            Addresses=c.Addresses.Concat(c.Locations.Select(a=>new AddressPreset{Label=a.Label,City=a.City??"",Address=a.Value})).ToList(),
            Contacts=c.Contacts.Concat(c.Phones.Select(p=>new ContactPreset{Label=p.Label,Person=p.Person??"",Phone=p.Value,
                Email=c.Emails.Find(e=>e.Label==p.Label)?.Value})).ToList(),Updated=c.UpdatedUtc,
            Prices=prices[c.Id].Select(p=>new Price{Key=p.ProductKey,Amount=p.Amount,Updated=p.UpdatedUtc}).ToList()
        }).ToList()};
    }
    static InvoiceDirectory ConvertBook(ClientBook book,InvoiceDirectory current)
    {
        var result=new InvoiceDirectory{Categories=current.Categories,Clients=new(){Records=current.Clients.Records.ToList()}};
        foreach(var row in book.Clients)
        {
            var p=row.Party;
            var key=Contract.Identity(p.TaxId,p.Name);
            var client=current.Clients.Records.SingleOrDefault(c=>Contract.Identity(c.TaxId,c.Name)==key);
            if(client==null)client=new Client{Id=Contract.InitialId(key),Name=p.Name,TradeName=p.TradeName,TaxId=p.TaxId,
                Phone=p.Phone,Address=p.Address,City=p.City,UpdatedUtc=row.Updated.ToUniversalTime()};
            if(!result.Clients.Records.Contains(client))result.Clients.Records.Add(client);
            foreach(var price in row.Prices)result.Prices.Records.Add(new(){ClientId=client.Id,ProductKey=price.Key,
                Amount=price.Amount,UpdatedUtc=price.Updated.ToUniversalTime()});
        }
        result.Validate();
        return result;
    }
    static bool Legacy(byte[] data)
    {
        using var reader=System.Xml.XmlReader.Create(new MemoryStream(data),new System.Xml.XmlReaderSettings{DtdProcessing=System.Xml.DtdProcessing.Prohibit,XmlResolver=null});
        reader.MoveToContent();
        return reader.NamespaceURI=="urn:glgoffice:clients:temporary:v1";
    }
    static InvoiceDirectory Upgrade(byte[] data,string root,InvoiceDirectory current)
    {
        var old=Documents.Read<ClientBook>(new MemoryStream(data));
        var next=ConvertBook(old,current);
        var backup=Path.Combine(root,"Backups");
        Directory.CreateDirectory(backup);
        InvoiceDirectory.Atomic(Path.Combine(backup,"Clients-"+Hash(data)+".xml"),data);
        return next;
    }
    int busy;
    void EnterWorkspace()
    {
        if(Interlocked.CompareExchange(ref busy,1,0)!=0)
            throw new IOException(Message("A sync or folder change is in progress.","მიმდინარეობს სინქრონიზაცია ან საქაღალდის შეცვლა."));
    }
    void LeaveWorkspace()=>Volatile.Write(ref busy,0);
    string RootFor(string? account,string? folder)=>
        Path.Combine(home,folder==null?"Local":Hash(System.Text.Encoding.UTF8.GetBytes(account+"|"+folder)));
    public bool Matches(Library library)=>Root==RootFor(library.Account,library.Folder);
    public void Select(string? account=null,string? folder=null)=>Switch(account,folder,null);
    public void SelectAndRemember(Library library)=>Switch(library.Account,library.Folder,library);
    void Switch(string? account,string? folder,Library? remember)
    {
        EnterWorkspace();
        try
        {
            var root=RootFor(account,folder);
            var data=ReadDirectory(root);
            // Publish the active mirror only when both its contents and the
            // preference are ready. A failed write must leave the old pair intact.
            if(remember!=null)Documents.Write(Path.Combine(home,"Library.xml"),remember);
            DirectoryData=data;
            Root=root;
        }
        finally { LeaveWorkspace(); }
    }
    static InvoiceDirectory ReadDirectory(string root)
    {
        Directory.CreateDirectory(Path.Combine(root,"Invoices"));
        var file=Path.Combine(root,"Invoices","Clients.xml");
        var cache=Path.GetDirectoryName(file)!;
        if(File.Exists(file)&&Legacy(File.ReadAllBytes(file)))
        {
            var next=Upgrade(File.ReadAllBytes(file),root,new());
            string pricePath=Path.Combine(cache,"Prices.xml");
            if(File.Exists(pricePath))next.Merge(new(){Prices=InvoiceDirectory.Parse<PriceList>(File.ReadAllBytes(pricePath))});
            InvoiceDirectory.Atomic(pricePath,InvoiceDirectory.Encode(next.Prices));
            InvoiceDirectory.Atomic(file,InvoiceDirectory.Encode(next.Clients));
        }
        return InvoiceDirectory.Read(cache);
    }
    public StockIndex Stock {get;set;}=new([]);
    public void Remember(InvoiceType bill,DateTime? when=null)
    {
        Directory.CreateDirectory(Cache);
        Reload();
        var changes=new ClientBook();
        changes.Remember(bill,when??DateTime.UtcNow,Stock);
        DirectoryData.Merge(ConvertBook(changes,DirectoryData));
        DirectoryData.Save(Cache);
    }
    public void Import(string source)
    {
        string name=Path.GetFileName(source);
        if(!Safe(name)||Reserved(name))throw new InvalidDataException(name);
        var bytes=File.ReadAllBytes(source);
        var bill=Documents.Read<InvoiceType>(new MemoryStream(bytes));
        var target=Path.Combine(Cache,name);
        if(File.Exists(target))throw new IOException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Already exists: " : "უკვე არსებობს: ")+name);
        string tmp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllBytes(tmp,bytes);File.Move(tmp,target);}finally{File.Delete(tmp);}
        Remember(bill,File.GetLastWriteTimeUtc(source));
    }
    public Product Priced(Product p,PartyType party)=>PricedCatalog([p],party).Single();
    public IEnumerable<Product> PricedCatalog(IEnumerable<Product> catalog,PartyType party)
    {
        var key=ClientBook.Key(party);
        var client=Book.Clients.FirstOrDefault(c=>ClientBook.Key(c.Party)==key);
        if(client==null||client.Prices.Count==0)return catalog;
        var prices=client.Prices.ToLookup(x=>x.Key,StringComparer.Ordinal);
        return catalog.Select(p=>prices[Stock.PriceKey(p.Code,p.Name,p.Unit)].FirstOrDefault() is Price price?
            p with{Price=price.Amount}:p);
    }
    // Serialize the application's check-and-replace operations with sync.
    public static FileStream InvoiceWriter(string file)=>
        File.Open(Path.Combine(Path.GetDirectoryName(Path.GetFullPath(file))!,".invoices.lock"),new FileStreamOptions {
            Mode=FileMode.CreateNew,Access=FileAccess.ReadWrite,Share=FileShare.None,Options=FileOptions.DeleteOnClose
        });
    public static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes));
    public static bool Reserved(string name)=>name.Equals(DirectoryStore.CategoryFile,StringComparison.OrdinalIgnoreCase)||name.Equals("Clients.xml",StringComparison.OrdinalIgnoreCase)||name.Equals("Prices.xml",StringComparison.OrdinalIgnoreCase);
    static bool Safe(string n)=>n.EndsWith(".xml",StringComparison.OrdinalIgnoreCase)&&n.Length<=180&&n.Length>4&&
        !n.Any(c=>char.IsControl(c)||"<>:\"/\\|?*".Contains(c))&&
        !System.Text.RegularExpressions.Regex.IsMatch(n,@"^(CON|AUX|PRN|NUL|COM\d|LPT\d)\s*\.",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
}
