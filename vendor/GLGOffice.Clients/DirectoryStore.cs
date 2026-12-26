using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using System.Xml.Serialization;
using System.Security.Cryptography;
using System.Text;

namespace GLGOffice.Clients;

public static class Contract
{
    public const string Clients = "urn:glgoffice:clients:v1";
    public const string Prices = "urn:glgoffice:clients:prices:v1";
    public static string Identity(string? taxId, string name) => string.IsNullOrWhiteSpace(taxId)
        ? "name:" + name.Trim().ToUpperInvariant() : "id:" + taxId.Trim().ToUpperInvariant();
    public static string Product(string? article,string name,string? unit) => string.IsNullOrWhiteSpace(article)
        ? "name:" + name.Trim().ToUpperInvariant() + "|" + unit?.Trim().ToUpperInvariant()
        : "sku:" + article.Trim().ToUpperInvariant();
    // The same imported person must get the same initial ID on offline replicas.
    public static Guid InitialId(string identity)
    {
        var bytes=SHA256.HashData(Encoding.UTF8.GetBytes(Clients+"|"+identity));
        bytes[6]=(byte)((bytes[6]&15)|128);
        bytes[8]=(byte)((bytes[8]&63)|128);
        return new Guid(bytes.AsSpan(0,16),bigEndian:true);
    }
}

[XmlRoot("Clients",Namespace=Contract.Clients)]
public class ClientList { [XmlElement("Client")] public List<Client> Records {get;set;}=[]; }
[XmlRoot("Prices",Namespace=Contract.Prices)]
public class PriceList { [XmlElement("Price")] public List<LastPrice> Records {get;set;}=[]; }
public record AddressPreset
{
    public string Label {get;set;}="";
    public string City {get;set;}="";
    public string Address {get;set;}="";
}
public record ContactPreset
{
    public string Label {get;set;}="";
    public string Person {get;set;}="";
    public string Phone {get;set;}="";
    public string? Email {get;set;}
}
public class Client
{
    [XmlAttribute("id")] public Guid Id {get;set;}
    [XmlAttribute("updatedUtc")] public DateTime UpdatedUtc {get;set;}
    [XmlAttribute("archived")] public bool Archived {get;set;}
    public string Name {get;set;}="";
    public string? TradeName {get;set;}
    public string? TaxId {get;set;}
    public string? City {get;set;}
    public string? Address {get;set;}
    public string? Phone {get;set;}
    [System.ComponentModel.Browsable(false), XmlElement("AddressPreset")]
    public List<AddressPreset> Addresses {get;set;}=[];
    [System.ComponentModel.Browsable(false), XmlElement("ContactPreset")]
    public List<ContactPreset> Contacts {get;set;}=[];
}
public class LastPrice
{
    [XmlAttribute("clientId")] public Guid ClientId {get;set;}
    [XmlAttribute("productKey")] public string ProductKey {get;set;}="";
    [XmlAttribute("currency")] public string Currency {get;set;}="GEL";
    [XmlAttribute("amount")] public decimal Amount {get;set;}
    [XmlAttribute("updatedUtc")] public DateTime UpdatedUtc {get;set;}
}

public sealed class DirectoryStore
{
    public ClientList Clients {get;set;}=new();
    public PriceList Prices {get;set;}=new();
    public static T Parse<T>(byte[] bytes)
    {
        var client=typeof(T)==typeof(ClientList);
        string root=client?"Clients":"Prices", ns=client?Contract.Clients:Contract.Prices;
        using var input=XmlReader.Create(new MemoryStream(bytes),new XmlReaderSettings{XmlResolver=null,DtdProcessing=DtdProcessing.Prohibit,MaxCharactersInDocument=16000000});
        var xml=XDocument.Load(input,LoadOptions.SetLineInfo);
        if(xml.Root?.Name!=XName.Get(root,ns))throw new InvalidDataException("Expected "+ns);
        using var resource=typeof(DirectoryStore).Assembly.GetManifestResourceStream($"GLGOffice.Clients.{root}.v1.xsd")!;
        using var reader=XmlReader.Create(resource);
        var schema=new XmlSchemaSet{XmlResolver=null};
        schema.Add(ns,reader);
        xml.Validate(schema,null);
        using var data=xml.CreateReader();
        var value=(T)new XmlSerializer(typeof(T)).Deserialize(data)!;
        if(value is ClientList c && c.Records.Any(x=>x.Id==Guid.Empty||x.UpdatedUtc.Kind!=DateTimeKind.Utc))
            throw new InvalidDataException("Expected nonempty client ID and UTC timestamp.");
        if(value is PriceList p && p.Records.Any(x=>x.ClientId==Guid.Empty||x.UpdatedUtc.Kind!=DateTimeKind.Utc||Canonical(x.ProductKey)!=x.ProductKey))
            throw new InvalidDataException("Invalid price key or timestamp.");
        if(value is ClientList list)
            foreach(var item in list.Records)
            {
                CheckLabels(item.Addresses.Select(a=>a.Label));
                CheckLabels(item.Contacts.Select(a=>a.Label));
            }
        return value;
        static void CheckLabels(IEnumerable<string> labels)
        {
            if(labels.GroupBy(l=>l.Trim(),StringComparer.OrdinalIgnoreCase).Any(g=>g.Count()>1))
                throw new InvalidDataException("Duplicate preset label.");
        }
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
        _=Encode(Clients);_=Encode(Prices);
        var ids=Clients.Records.Select(c=>c.Id).ToHashSet();
        if(Prices.Records.Any(p=>!ids.Contains(p.ClientId)))throw new InvalidDataException("Prices.xml references an unknown client.");
        if(Clients.Records.GroupBy(c=>Contract.Identity(c.TaxId,c.Name)).Any(g=>g.Count()>1))
            throw new InvalidDataException("Duplicate client identity.");
    }
    public static DirectoryStore Read(string folder)
    {
        string clients=Path.Combine(folder,"Clients.xml"),prices=Path.Combine(folder,"Prices.xml");
        var result=new DirectoryStore();
        if(File.Exists(clients))result.Clients=Parse<ClientList>(File.ReadAllBytes(clients));
        if(File.Exists(prices))result.Prices=Parse<PriceList>(File.ReadAllBytes(prices));
        result.Validate();
        return result;
    }
    public void Merge(DirectoryStore other)
    {
        var result=new DirectoryStore();
        result.Clients.Records=Clients.Records.Concat(other.Clients.Records).GroupBy(x=>x.Id).OrderBy(g=>g.Key)
            .Select(g=>g.OrderByDescending(x=>x.UpdatedUtc).ThenBy(x=>System.Text.Json.JsonSerializer.Serialize(x),StringComparer.Ordinal).First()).ToList();
        result.Prices.Records=Prices.Records.Concat(other.Prices.Records).GroupBy(x=>(x.ClientId,x.ProductKey,x.Currency))
            .OrderBy(g=>g.Key.ClientId).ThenBy(g=>g.Key.ProductKey,StringComparer.Ordinal)
            .Select(g=>g.OrderByDescending(x=>x.UpdatedUtc).ThenByDescending(x=>x.Amount).First()).ToList();
        result.Validate();
        Clients=result.Clients;Prices=result.Prices;
    }
    public static void Atomic(string path,byte[] data)
    {
        if(File.Exists(path)&&File.ReadAllBytes(path).SequenceEqual(data))return;
        string tmp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllBytes(tmp,data);File.Move(tmp,path,true);}finally{File.Delete(tmp);}
    }
    public void Save(string folder)
    {
        Validate();
        Directory.CreateDirectory(folder);
        using var lease=File.Open(Path.Combine(folder,".clients.lock"),FileMode.OpenOrCreate,FileAccess.ReadWrite,FileShare.None);
        var latest=Read(folder);
        Merge(latest);
        Atomic(Path.Combine(folder,"Clients.xml"),Encode(Clients));
        Atomic(Path.Combine(folder,"Prices.xml"),Encode(Prices));
    }
}
