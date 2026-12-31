using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using System.Xml.Serialization;
using System.Security.Cryptography;
using System.Text;

using GLGOffice.Clients;

namespace GLGOffice.Invoices.Pricing;

public static class PriceContract
{
    public const string Prices="urn:glgoffice:invoices:prices:v1";
    internal const string Legacy="urn:glgoffice:clients:prices:v1";
}

[XmlRoot("Prices",Namespace=PriceContract.Prices)]
public class PriceList { [XmlElement("Price")] public List<LastPrice> Records {get;set;}=[]; }
public class LastPrice
{
    [XmlAttribute("clientId")] public Guid ClientId {get;set;}
    [XmlAttribute("productKey")] public string ProductKey {get;set;}="";
    [XmlAttribute("currency")] public string Currency {get;set;}="GEL";
    [XmlAttribute("amount")] public decimal Amount {get;set;}
    [XmlAttribute("updatedUtc")] public DateTime UpdatedUtc {get;set;}
}

public sealed class InvoiceDirectory
{
    public CategoryList Categories {get;set;}=new();
    public ClientList Clients {get;set;}=new();
    public PriceList Prices {get;set;}=new();
    public static T Parse<T>(byte[] bytes)
    {
        if(typeof(T)==typeof(ClientList)||typeof(T)==typeof(CategoryList))return DirectoryStore.Parse<T>(bytes);
        if(typeof(T)!=typeof(PriceList))throw new InvalidDataException();
        const string root="Prices", ns=PriceContract.Prices;
        using var input=XmlReader.Create(new MemoryStream(bytes),new XmlReaderSettings{XmlResolver=null,DtdProcessing=DtdProcessing.Prohibit,MaxCharactersInDocument=16000000});
        var xml=XDocument.Load(input,LoadOptions.SetLineInfo);
        if(xml.Root?.Name==XName.Get(root,PriceContract.Legacy))
        {
            foreach(var node in xml.Root.DescendantsAndSelf())
            {
                if(node.Name.NamespaceName!=PriceContract.Legacy)throw new InvalidDataException("Mixed price namespaces.");
                node.Name=XName.Get(node.Name.LocalName,ns);
            }
        }
        if(xml.Root?.Name!=XName.Get(root,ns))throw new InvalidDataException("Expected "+ns);
        using var resource=typeof(InvoiceDirectory).Assembly.GetManifestResourceStream("GLGOffice.Invoices.Pricing.Prices.v1.xsd")!;
        using var reader=XmlReader.Create(resource);
        var schema=new XmlSchemaSet{XmlResolver=null};
        schema.Add(ns,reader);
        xml.Validate(schema,null);
        using var data=xml.CreateReader();
        var value=(T)new XmlSerializer(typeof(T)).Deserialize(data)!;
        if(value is PriceList p && p.Records.Any(x=>x.ClientId==Guid.Empty||x.UpdatedUtc.Kind!=DateTimeKind.Utc||Canonical(x.ProductKey)!=x.ProductKey))
            throw new InvalidDataException("Invalid price key or timestamp.");
        return value;
    }
    static string Canonical(string key)=>key.StartsWith("sku:")?"sku:"+key[4..].Trim().ToUpperInvariant():
        key.StartsWith("name:")?"name:"+key[5..].Trim().ToUpperInvariant():"";
    public static byte[] Encode<T>(T data)
    {
        using var output=new MemoryStream();
        new XmlSerializer(typeof(T)).Serialize(output,data);
        var bytes=output.ToArray();
        _=Parse<T>(bytes);
        return bytes;
    }
    public void Validate()
    {
        new DirectoryStore{Categories=Categories,Clients=Clients}.Validate();_=Encode(Prices);
        var ids=Clients.Records.Select(c=>c.Id).ToHashSet();
        if(Prices.Records.Any(p=>!ids.Contains(p.ClientId)))throw new InvalidDataException("Prices.xml references an unknown client.");
        if(Clients.Records.GroupBy(c=>Contract.Identity(c.TaxId,c.Name)).Any(g=>g.Count()>1))
            throw new InvalidDataException("Duplicate client identity.");
    }
    RecordSnapshot<Client,Guid>? readClients;
    RecordSnapshot<Category,Guid>? readCategories;
    RecordSnapshot<LastPrice,(Guid,string,string)>? readPrices;
    string? source;
    void Track(string folder)
    {
        source=Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        // Match the default applied by Parse to records imported without a creation date.
        foreach(var c in Clients.Records)if(c.CreatedUtc==default)c.CreatedUtc=c.UpdatedUtc;
        readClients=new(Clients.Records,c=>c.Id);
        readCategories=new(Categories.Records,c=>c.Id);
        readPrices=new(Prices.Records,p=>(p.ClientId,p.ProductKey,p.Currency));
    }
    public static InvoiceDirectory Read(string folder)
    {
        string clients=Path.Combine(folder,"Clients.xml"),prices=Path.Combine(folder,"Prices.xml");
        var result=new InvoiceDirectory();
        var cat=Path.Combine(folder,DirectoryStore.CategoryFile);
        if(File.Exists(cat))result.Categories=Parse<CategoryList>(File.ReadAllBytes(cat));
        if(File.Exists(clients))result.Clients=Parse<ClientList>(File.ReadAllBytes(clients));
        if(File.Exists(prices))result.Prices=Parse<PriceList>(File.ReadAllBytes(prices));
        result.Validate();
        result.Track(folder);
        return result;
    }
    public void Merge(InvoiceDirectory other)
    {
        var result=new InvoiceDirectory();
        var directory=new DirectoryStore{Clients=Clients,Categories=Categories};
        directory.Merge(new DirectoryStore{Clients=other.Clients,Categories=other.Categories});
        result.Clients=directory.Clients;result.Categories=directory.Categories;
        result.Prices.Records=Prices.Records.Concat(other.Prices.Records).GroupBy(x=>(x.ClientId,x.ProductKey,x.Currency))
            .OrderBy(g=>g.Key.ClientId).ThenBy(g=>g.Key.ProductKey,StringComparer.Ordinal)
            .Select(g=>g.OrderByDescending(x=>x.UpdatedUtc).ThenByDescending(x=>x.Amount).First()).ToList();
        result.Validate();
        Clients=result.Clients;Categories=result.Categories;Prices=result.Prices;
    }
    public static void Atomic(string path,byte[] data)=>DirectoryStore.Atomic(path,data);
    public void Save(string folder)
    {
        Validate();
        Directory.CreateDirectory(folder);
        using var lease=File.Open(Path.Combine(folder,".clients.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        var latest=Read(folder);
        var pending=new InvoiceDirectory();
        if(string.Equals(source,Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)),
            OperatingSystem.IsWindows()?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal))
        {
            pending.Categories.Records=readCategories!.Reconcile(Categories.Records,latest.Categories.Records,DirectoryStore.CategoryFile,x=>x.Label);
            pending.Clients.Records=readClients!.Reconcile(Clients.Records,latest.Clients.Records,"Clients.xml",x=>x.Name);
            pending.Prices.Records=readPrices!.Reconcile(Prices.Records,latest.Prices.Records,"Prices.xml",x=>x.ProductKey);
            pending.Validate();
        }
        else
        {
            // Preserve the timestamp import contract for a newly constructed directory.
            pending=latest;
            pending.Merge(this);
        }
        Atomic(Path.Combine(folder,DirectoryStore.CategoryFile),Encode(pending.Categories));
        Atomic(Path.Combine(folder,"Clients.xml"),Encode(pending.Clients));
        Atomic(Path.Combine(folder,"Prices.xml"),Encode(pending.Prices));
        Prices=pending.Prices;
        Clients=pending.Clients;
        Categories=pending.Categories;
        Track(folder);
    }
}
