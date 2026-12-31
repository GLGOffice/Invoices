using System.Xml;
using System.Xml.Linq;
using System.Xml.Schema;
using System.Xml.Serialization;
using System.Security.Cryptography;
using System.Text;

namespace GLGOffice.Clients;

public static class Contract
{
    public const string Categories="urn:glgoffice:clients:categories:v1";
    public const string Clients = "urn:glgoffice:clients:v1";
    public static string Identity(string? taxId, string name) => string.IsNullOrWhiteSpace(taxId)
        ? "name:" + name.Trim().ToUpperInvariant() : "id:" + taxId.Trim().ToUpperInvariant();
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
public partial class Client
{
    [XmlAttribute("id")] public Guid Id {get;set;}
    [XmlAttribute("updatedUtc")] public DateTime UpdatedUtc {get;set;}
    [XmlAttribute("archived")] public bool Archived {get;set;}
    [XmlElement(Order=0)] public string Name {get;set;}="";
    [XmlElement(Order=1)] public string? TradeName {get;set;}
    [XmlElement(Order=2)] public string? TaxId {get;set;}
    [XmlElement(Order=3)] public string? City {get;set;}
    [XmlElement(Order=4)] public string? Address {get;set;}
    [XmlElement(Order=5)] public string? Phone {get;set;}
    [System.ComponentModel.Browsable(false), XmlElement("AddressPreset",Order=6)]
    public List<AddressPreset> Addresses {get;set;}=[];
    [System.ComponentModel.Browsable(false), XmlElement("ContactPreset",Order=7)]
    public List<ContactPreset> Contacts {get;set;}=[];
}
public sealed class DirectoryStore
{
    public const string CategoryFile="Clients.Categories.xml";
    public CategoryList Categories {get;set;}=new();
    public ClientList Clients {get;set;}=new();
    public static T Parse<T>(byte[] bytes)
    {
        bool categories=typeof(T)==typeof(CategoryList);
        if(!categories&&typeof(T)!=typeof(ClientList))throw new InvalidDataException();
        string root=categories?"Categories":"Clients", ns=categories?Contract.Categories:Contract.Clients;
        using var input=XmlReader.Create(new MemoryStream(bytes),new XmlReaderSettings{XmlResolver=null,DtdProcessing=DtdProcessing.Prohibit,MaxCharactersInDocument=16000000});
        var xml=XDocument.Load(input,LoadOptions.SetLineInfo);
        if(xml.Root?.Name!=XName.Get(root,ns))throw new InvalidDataException("Expected "+ns);
        using var resource=typeof(DirectoryStore).Assembly.GetManifestResourceStream($"GLGOffice.Clients.{root}.v1.xsd")!;
        using var reader=XmlReader.Create(resource);
        var schema=new XmlSchemaSet{XmlResolver=null};
        schema.Add(ns,reader);
        xml.Validate(schema,null);
        // The LINQ reader lacks ReadElementContentAsBase64. Reopen the validated bytes with the same restrictions.
        using var data=XmlReader.Create(new MemoryStream(bytes),input.Settings);
        var value=(T)new XmlSerializer(typeof(T)).Deserialize(data)!;
        if(value is ClientList c && c.Records.Any(x=>x.Id==Guid.Empty||x.UpdatedUtc.Kind!=DateTimeKind.Utc))
            throw new InvalidDataException("Expected nonempty client ID and UTC timestamp.");
        if(value is CategoryList cats)
        {
            if(cats.Records.Any(x=>x.Id==Guid.Empty||x.UpdatedUtc!=default&&x.UpdatedUtc.Kind!=DateTimeKind.Utc))
                throw new InvalidDataException("Invalid category.");
            CheckLabels(cats.Records.Select(x=>x.Label));
        }
        if(value is ClientList list)
            foreach(var item in list.Records)
            {
                item.ValidateFields();
                if(item.CreatedUtc==default)item.CreatedUtc=item.UpdatedUtc;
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
        _=Encode(Clients);
        _=Encode(Categories);
        var cats=Categories.Records.Select(x=>x.Id).ToHashSet();
        var records=Clients.Records.ToDictionary(x=>x.Id);
        var done=new HashSet<Guid>();
        foreach(var entity in records.Values)
        {
            if(entity.CategoryIds.Any(id=>!cats.Contains(id)))throw new InvalidDataException("Unknown category.");
            if(entity.Links.Any(l=>l.TargetId==entity.Id||!records.ContainsKey(l.TargetId)))throw new InvalidDataException("Invalid link.");
            var chain=new HashSet<Guid>();
            for(Client? next=entity;next!=null&&!done.Contains(next.Id);)
            {
                if(!chain.Add(next.Id))throw new InvalidDataException("Hierarchy cycle.");
                next=next.ParentId is Guid id ? records.GetValueOrDefault(id)??throw new InvalidDataException("Missing parent.") : null;
            }
            done.UnionWith(chain);
        }
        if(Clients.Records.GroupBy(c=>Contract.Identity(c.TaxId,c.Name)).Any(g=>g.Count()>1))
            throw new InvalidDataException("Duplicate client identity.");
    }
    RecordSnapshot<Client,Guid>? readClients;
    RecordSnapshot<Category,Guid>? readCategories;
    string? source;
    void Track(string folder)
    {
        source=Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        // Match the default applied by Parse to records imported without a creation date.
        foreach(var c in Clients.Records)if(c.CreatedUtc==default)c.CreatedUtc=c.UpdatedUtc;
        readClients=new(Clients.Records,c=>c.Id);
        readCategories=new(Categories.Records,c=>c.Id);
    }
    public static DirectoryStore Read(string folder)
    {
        string clients=Path.Combine(folder,"Clients.xml");
        var result=new DirectoryStore();
        var categories=Path.Combine(folder,CategoryFile);
        if(File.Exists(categories))result.Categories=Parse<CategoryList>(File.ReadAllBytes(categories));
        if(File.Exists(clients))result.Clients=Parse<ClientList>(File.ReadAllBytes(clients));
        result.Validate();
        result.Track(folder);
        return result;
    }
    public void Merge(DirectoryStore other)
    {
        var result=new DirectoryStore();
        result.Categories.Records=Categories.Records.Concat(other.Categories.Records).GroupBy(x=>x.Id).OrderBy(g=>g.Key)
            .Select(g=>g.OrderByDescending(x=>x.UpdatedUtc).ThenBy(x=>x.Label,StringComparer.Ordinal).ThenBy(x=>x.Color,StringComparer.Ordinal).First()).ToList();
        result.Clients.Records=Clients.Records.Concat(other.Clients.Records).GroupBy(x=>x.Id).OrderBy(g=>g.Key)
            .Select(g=>g.OrderByDescending(x=>x.UpdatedUtc).ThenBy(x=>System.Text.Json.JsonSerializer.Serialize(x),StringComparer.Ordinal).First()).ToList();
        result.Validate();
        Clients=result.Clients;Categories=result.Categories;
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
        var pending=new DirectoryStore();
        if(string.Equals(source,Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder)),
            OperatingSystem.IsWindows()?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal))
        {
            pending.Categories.Records=readCategories!.Reconcile(Categories.Records,latest.Categories.Records,CategoryFile,x=>x.Label);
            pending.Clients.Records=readClients!.Reconcile(Clients.Records,latest.Clients.Records,"Clients.xml",x=>x.Name);
            pending.Validate();
        }
        else
        {
            // Preserve the timestamp import contract for a newly constructed directory.
            pending=latest;
            pending.Merge(this);
        }
        Atomic(Path.Combine(folder,CategoryFile),Encode(pending.Categories));
        Atomic(Path.Combine(folder,"Clients.xml"),Encode(pending.Clients));
        Clients=pending.Clients;
        Categories=pending.Categories;
        Track(folder);
    }
}
