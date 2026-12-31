using System.Net.Mail;
using System.Xml.Serialization;

namespace GLGOffice.Clients;

[XmlRoot("Categories",Namespace=Contract.Categories)]
public sealed class CategoryList
{
    [XmlElement("Category")] public List<Category> Records {get;set;}=[];
}
public sealed class Category
{
    [XmlAttribute("id")] public Guid Id {get;set;}
    [XmlAttribute("label")] public string Label {get;set;}="";
    [XmlAttribute("color")] public string Color {get;set;}="36,101,165";
    [XmlAttribute("updatedUtc")] public DateTime UpdatedUtc {get;set;}
    public bool ShouldSerializeUpdatedUtc()=>UpdatedUtc!=default;
    public override string ToString()=>Label;
}
public class Contact
{
    [XmlAttribute("label")] public string Label {get;set;}="";
    [XmlAttribute("isPrimary")] public bool IsPrimary {get;set;}
    [XmlAttribute("value")] public string Value {get;set;}="";
    [XmlAttribute("person")] public string? Person {get;set;}
}
public sealed class Location:Contact
{
    [XmlAttribute("country")] public string? Country {get;set;}
    [XmlAttribute("region")] public string? Region {get;set;}
    [XmlAttribute("city")] public string? City {get;set;}
    [XmlAttribute("district")] public string? District {get;set;}
    [XmlAttribute("street")] public string? Street {get;set;}
    [XmlAttribute("building")] public string? Building {get;set;}
    [XmlAttribute("unit")] public string? Unit {get;set;}
    [XmlAttribute("postalCode")] public string? PostalCode {get;set;}
    public decimal? Latitude {get;set;}
    public decimal? Longitude {get;set;}
    public bool ShouldSerializeLatitude()=>Latitude.HasValue;
    public bool ShouldSerializeLongitude()=>Longitude.HasValue;
}
public sealed class Relationship
{
    [XmlAttribute("targetId")] public Guid TargetId {get;set;}
    [XmlAttribute("label")] public string Label {get;set;}="";
}
public sealed class Fact
{
    [XmlAttribute("key")] public string Key {get;set;}="";
    [XmlAttribute("value")] public string Value {get;set;}="";
}
public partial class Client
{
    [XmlAttribute("createdUtc")] public DateTime CreatedUtc {get;set;}
    public bool ShouldSerializeCreatedUtc()=>CreatedUtc!=default;
    [XmlElement(Order=8)] public Guid? ParentId {get;set;}
    public bool ShouldSerializeParentId()=>ParentId.HasValue;
    [XmlElement(Order=9)] public bool? IsTaxPayer {get;set;}
    public bool ShouldSerializeIsTaxPayer()=>IsTaxPayer.HasValue;
    [XmlElement("CategoryId",Order=10)] public List<Guid> CategoryIds {get;set;}=[];
    [XmlElement("Metadata",Order=11)] public List<Fact> Metadata {get;set;}=[];
    [XmlElement("Telephone",Order=12)] public List<Contact> Phones {get;set;}=[];
    [XmlElement("Email",Order=13)] public List<Contact> Emails {get;set;}=[];
    [XmlElement("Location",Order=14)] public List<Location> Locations {get;set;}=[];
    [XmlElement("Link",Order=15)] public List<Relationship> Links {get;set;}=[];
    public override string ToString()=>Name+(TaxId==null?"":"  ·  "+TaxId);

    public static bool ValidEmail(string value)=>MailAddress.TryCreate(value,out var m)
        &&m.Address==value&&m.Host.Contains('.')&&!m.Host.EndsWith('.');
    internal void ValidateFields()
    {
        static void Unique(IEnumerable<string> keys)
        {
            if(keys.GroupBy(x=>x.Trim(),StringComparer.OrdinalIgnoreCase).Any(g=>g.Count()>1))
                throw new InvalidDataException("Duplicate label or key.");
        }
        if(CreatedUtc!=default && (CreatedUtc.Kind!=DateTimeKind.Utc||CreatedUtc>UpdatedUtc))
            throw new InvalidDataException("Invalid creation date.");
        Logo?.Validate();
        Unique(Metadata.Select(x=>x.Key));
        foreach(IEnumerable<Contact> group in new IEnumerable<Contact>[]{Phones,Emails,Locations})
        {
            Unique(group.Select(x=>x.Label));
            if(group.Any()&&group.Count(x=>x.IsPrimary)!=1)
                throw new InvalidDataException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Choose one primary entry for each type." : "აირჩიეთ ერთი ძირითადი ჩანაწერი თითოეული ტიპისთვის."));
        }
        if(Emails.Any(e=>!ValidEmail(e.Value)))throw new InvalidDataException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Invalid email address" : "არასწორი ელფოსტა"));
        if(Phones.Any(p=>!System.Text.RegularExpressions.Regex.IsMatch(p.Value,@"\A\+[1-9][0-9]{5,14}\z")))
            throw new InvalidDataException("Expected E.164 phone.");
        if(Locations.Any(x=>x.Latitude.HasValue!=x.Longitude.HasValue||x.Latitude is < -90 or > 90||x.Longitude is < -180 or > 180))
            throw new InvalidDataException("Invalid coordinates.");
        if(CategoryIds.Distinct().Count()!=CategoryIds.Count||Links.DistinctBy(l=>(l.TargetId,l.Label)).Count()!=Links.Count)
            throw new InvalidDataException("Duplicate category or link.");
    }
}
