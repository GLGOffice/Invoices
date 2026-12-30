using GLGOffice.Invoices.Pricing;
using GLGOffice.Clients;
using System.Security.Cryptography;
using GLGOffice.Invoices.Models;
using GLGOffice.Sync.Abstractions;
namespace GLGOffice.Invoices.Services;
public class Workspace(string home)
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
    public void Select(string? account=null,string? folder=null)
    {
        var root=Path.Combine(home,folder==null?"Local":Hash(System.Text.Encoding.UTF8.GetBytes(account+"|"+folder)));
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
        DirectoryData=InvoiceDirectory.Read(cache);
        Root=root;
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
    public static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes));
    public static bool Reserved(string name)=>name.Equals(DirectoryStore.CategoryFile,StringComparison.OrdinalIgnoreCase)||name.Equals("Clients.xml",StringComparison.OrdinalIgnoreCase)||name.Equals("Prices.xml",StringComparison.OrdinalIgnoreCase);
    static bool Safe(string n)=>n.EndsWith(".xml",StringComparison.OrdinalIgnoreCase)&&n.Length<=180&&n.Length>4&&
        !n.Any(c=>char.IsControl(c)||"<>:\"/\\|?*".Contains(c))&&
        !System.Text.RegularExpressions.Regex.IsMatch(n,@"^(CON|AUX|PRN|NUL|COM\d|LPT\d)\s*\.",System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    public async Task<List<string>> Sync(IRemoteFolder remote,IProgress<string> progress,CancellationToken ct)
    {
        var entries=(await remote.List(ct)).Where(e=>Safe(e.Name)).ToLookup(e=>e.Name,StringComparer.OrdinalIgnoreCase);
        var names=entries.Select(x=>x.Key).Concat(Directory.GetFiles(Cache).Select(f=>Path.GetFileName(f)).Where(Safe))
           .Distinct(StringComparer.OrdinalIgnoreCase).Where(n=>!Reserved(n)).ToArray();
        List<string> messages=[];
        Directory.CreateDirectory(Path.Combine(Root,"State"));
        foreach(string name in names)
        {
            ct.ThrowIfCancellationRequested();
            progress.Report(name);
            try
            {
                if(entries[name].Count()>1)throw new IOException("Duplicate names on Drive");
                var entry=entries[name].SingleOrDefault();
                var file=Path.Combine(Cache,name);
                var state=Path.Combine(Root,"State",Hash(System.Text.Encoding.UTF8.GetBytes(name.ToUpperInvariant())));
                var baseline=File.Exists(state)?File.ReadAllText(state):null;
                byte[]? local=File.Exists(file)?File.ReadAllBytes(file):null;
                byte[]? cloud=entry==null?null:await remote.Get(entry,ct);
                var a=local==null?null:Hash(local);
                var b=cloud==null?null:Hash(cloud);
                if(a==b)
                {
                    Documents.Read<InvoiceType>(new MemoryStream(local!));
                    File.WriteAllText(state,a!);continue;
                }
                byte[] next;
                {
                    if(local!=null)Documents.Read<InvoiceType>(new MemoryStream(local));
                    if(cloud!=null)Documents.Read<InvoiceType>(new MemoryStream(cloud));
                    if(local!=null&&cloud!=null&&a!=baseline&&b!=baseline)
                    {
                        Directory.CreateDirectory(Path.Combine(Root,"Conflicts"));
                        File.WriteAllBytes(Path.Combine(Root,"Conflicts",Hash(cloud)+".xml"),cloud);
                        throw new IOException("Conflict • ../Conflicts/"+Hash(cloud)+".xml");
                    }
                    next=(local==null||cloud!=null&&a==baseline)?cloud!:local;
                }
                var hash=Hash(next);
                ct.ThrowIfCancellationRequested();
                if(hash!=b)await remote.Put(name,next,entry,ct);
                if(hash!=a)
                {
                    if((File.Exists(file)?Hash(File.ReadAllBytes(file)):null)!=a)throw new IOException("Local file changed");
                    string tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
                    try{File.WriteAllBytes(tmp,next);File.Move(tmp,file,true);}finally{File.Delete(tmp);}

                }
                File.WriteAllText(state,hash);
                messages.Add((hash==a?"↑ ":hash==b?"↓ ":"↔ ")+name);
            }
            catch(Exception e) when(e is not OperationCanceledException){messages.Add("! "+name+" — "+e.GetBaseException().Message);}
        }
        try
        {
            ct.ThrowIfCancellationRequested();
            Reload();
            if(entries[DirectoryStore.CategoryFile].Count()>1||entries["Clients.xml"].Count()>1||entries["Prices.xml"].Count()>1)throw new IOException("Duplicate directory files");
            var cat=entries[DirectoryStore.CategoryFile].SingleOrDefault();
            var categories=cat==null?null:await remote.Get(cat,ct);
            var c=entries["Clients.xml"].SingleOrDefault();
            var p=entries["Prices.xml"].SingleOrDefault();
            if(c==null&&p!=null)throw new InvalidDataException("Missing remote Clients.xml");
            var contacts=c==null?null:await remote.Get(c,ct);
            var prices=p==null?null:await remote.Get(p,ct);
            if(categories==null&&DirectoryData.Categories.Records.Count==0&&contacts==null&&DirectoryData.Clients.Records.Count==0)return messages;
            var data=new InvoiceDirectory();
            if(contacts!=null)
            {
                if(Legacy(contacts))data=Upgrade(contacts,Root,DirectoryData);
                else data.Clients=InvoiceDirectory.Parse<ClientList>(contacts);
            }
            if(categories!=null)data.Categories=InvoiceDirectory.Parse<CategoryList>(categories);
            if(prices!=null)data.Merge(new(){Prices=InvoiceDirectory.Parse<PriceList>(prices)});
            data.Validate();
            DirectoryData.Merge(data);
            DirectoryData.Save(Cache);
            foreach(var pair in new[]{(CategoriesFile,cat,categories),(Sidecar,c,contacts),(PriceFile,p,prices)})
            {
                ct.ThrowIfCancellationRequested();
                string name=Path.GetFileName(pair.Item1);
                var bytes=File.ReadAllBytes(pair.Item1);
                if(pair.Item3!=null&&bytes.SequenceEqual(pair.Item3))continue;
                progress.Report(name);
                await remote.Put(name,bytes,pair.Item2,ct);
                messages.Add("↑ "+name);
            }
        }
        catch(Exception e) when(e is not OperationCanceledException){messages.Add("! Clients.xml / Prices.xml — "+e.GetBaseException().Message);}
        return messages;
    }
}
