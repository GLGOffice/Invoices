using System.Security.Cryptography;
using System.Xml.Serialization;
using GLGOffice.Invoices.Models;

namespace GLGOffice.Invoices.Services;

[XmlRoot("Clients",Namespace="urn:glgoffice:clients:temporary:v1")]
public class ClientBook
{
    [XmlElement("Client")] public List<Customer> Clients {get;set;}=[];
    public static string Key(PartyType party)=>string.IsNullOrWhiteSpace(party.TaxId)?
        "name:"+party.Name.Trim().ToUpperInvariant():"id:"+party.TaxId.Trim().ToUpperInvariant();
    public static string Sku(string? article,string name,string? unit)=>string.IsNullOrWhiteSpace(article)?
        "name:"+name.Trim().ToUpperInvariant()+"|"+unit?.Trim().ToUpperInvariant():"sku:"+article.Trim().ToUpperInvariant();
    public void Remember(InvoiceType invoice,DateTime utc,StockIndex? stock=null)
    {
        var client=new Customer{Party=invoice.Client,Updated=utc};
        foreach(var row in invoice.Items)
        {
            var key=stock?.PriceKey(row.Article,row.Name,row.Unit)??Sku(row.Article,row.Name,row.Unit);
            client.Prices.RemoveAll(x=>x.Key==key);
            client.Prices.Add(new(){Key=key,Amount=row.UnitPrice,Updated=utc});
        }
        Merge(new(){Clients=[client]});
    }
    public void Merge(ClientBook other)
    {
        Clients=Clients.Concat(other.Clients).GroupBy(x=>Key(x.Party)).OrderBy(g=>g.Key,StringComparer.Ordinal)
          .Select(g=>{
            var latest=g.OrderByDescending(x=>x.Updated).ThenBy(x=>System.Text.Json.JsonSerializer.Serialize(x.Party),StringComparer.Ordinal).First();
            if(string.IsNullOrWhiteSpace(latest.Party.Name))throw new InvalidDataException("Clients.xml — Name");
            return new Customer{Party=latest.Party,Updated=latest.Updated,
                Prices=g.SelectMany(x=>x.Prices).GroupBy(x=>x.Key).OrderBy(p=>p.Key,StringComparer.Ordinal)
                .Select(p=>p.OrderByDescending(x=>x.Updated).ThenByDescending(x=>x.Amount).First()).ToList()};
          }).ToList();
    }
}
public class Customer
{
    [XmlIgnore] public List<GLGOffice.Clients.AddressPreset> Addresses {get;set;}=[];
    [XmlIgnore] public List<GLGOffice.Clients.ContactPreset> Contacts {get;set;}=[];
    [XmlAttribute]public DateTime Updated {get;set;}
    public PartyType Party {get;set;}=new();
    [XmlElement("Price")]public List<Price> Prices {get;set;}=[];
}
public class Price
{
    [XmlAttribute]public string Key {get;set;}="";
    [XmlAttribute]public DateTime Updated {get;set;}
    [XmlAttribute]public decimal Amount {get;set;}
}
