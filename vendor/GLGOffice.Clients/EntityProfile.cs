using System.ComponentModel;
using System.Security.Cryptography;
using System.Text.Json.Serialization;
using System.Xml.Serialization;

namespace GLGOffice.Clients;

public enum EntityType
{
    Auto, Individual, Company, SmallBusiness, Government, Market, Warehouse, Workshop, Factory, Branch, Group, Transport
}

public partial class Client
{
    [XmlAttribute("entityType"), DefaultValue(EntityType.Auto)]
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault), JsonConverter(typeof(JsonStringEnumConverter<EntityType>))]
    public EntityType EntityType { get; set; }

    [XmlElement(Order=16), Browsable(false), JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public ClientLogo? Logo { get; set; }

    public EntityType EffectiveType()
    {
        if(EntityType!=EntityType.Auto) return EntityType;
        string? code=TaxId?.Trim();
        if(code!=null && code.All(char.IsAsciiDigit)){
            if(code.Length==11) return EntityType.Individual;
            if(code.Length==9) return EntityType.Company;
        }
        return ParentId.HasValue ? EntityType.Branch : EntityType.Group;
    }

    // Resolve dynamically, so moving a client or changing an ancestor never
    // requires copying images to descendants or rewriting their timestamps.
    public Client? LogoOwner(IEnumerable<Client> clients)
    {
        if(Logo!=null) return this;
        if(ParentId==null) return null;
        var index=clients.ToDictionary(c=>c.Id);
        var visited=new HashSet<Guid>{Id};
        var current=this;
        while(current.ParentId is Guid id && visited.Add(id) && index.TryGetValue(id,out current))
            if(current.Logo!=null) return current;
        return null;
    }
}

public sealed class ClientLogo
{
    public const int MaxBytes=256*1024;
    [XmlElement(DataType="base64Binary")] public byte[]? Data {get;set;}
    public string? Href {get;set;}

    // A link is a portable, content-addressed sibling of Clients.xml.
    // Never resolve absolute paths, UNC shares or URLs from imported data.
    public static string FileName(byte[] png)=>"ClientLogo-"+Convert.ToHexStringLower(SHA256.HashData(png))+".png";
    public static bool IsFileName(string name)=>name.Length==79 && name.StartsWith("ClientLogo-",StringComparison.Ordinal) &&
        name.EndsWith(".png",StringComparison.Ordinal) && name.AsSpan(11,64).IndexOfAnyExcept("0123456789abcdef")<0;

    public static void CheckPng(byte[] png)
    {
        if(png.Length is < 33 or > MaxBytes || !png.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10})
            || !png.AsSpan(12,4).SequenceEqual("IHDR"u8)
            || System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(16)) is 0 or > 512
            || System.Buffers.Binary.BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(20)) is 0 or > 512)
            throw new InvalidDataException("Expected a PNG logo up to 512 × 512 pixels and 256 KiB.");
    }
    internal void Validate()
    {
        if((Data==null)==(Href==null) || Href!=null&&!IsFileName(Href))
            throw new InvalidDataException("Invalid logo reference.");
        if(Data!=null) CheckPng(Data);
    }

    public static byte[] ReadFile(string folder,string href)
    {
        if(!IsFileName(href)) throw new InvalidDataException("Invalid logo reference.");
        var file=new FileInfo(Path.Combine(folder,href));
        if(!file.Exists || file.Attributes.HasFlag(FileAttributes.ReparsePoint) || file.Length>MaxBytes)
            throw new InvalidDataException("Logo unavailable.");
        using var stream=file.OpenRead();
        byte[] png=new byte[checked((int)file.Length)];
        stream.ReadExactly(png);
        CheckPng(png);
        if(FileName(png)!=href) throw new InvalidDataException("Incorrect logo file.");
        return png;
    }
}
