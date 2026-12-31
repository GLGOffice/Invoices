using System.Globalization;
using System.Text.Json;
using GLGOffice.Clients;
using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Pricing;

namespace GLGOffice.Invoices.Services;

public enum SyncChoice { Local, Skip, Drive }
public enum SyncKind { Invoice, Client, Category, Price }
public sealed record SyncDifference(string Field, string? Local, string? Drive)
{
    public string? ProductName { get; init; }
    public string? Article { get; init; }
}

// A null result cancels the entire review. An omitted row stays unresolved.
// Keys are the exact preview objects, never a potentially duplicate display name.
public delegate Task<IReadOnlyDictionary<SyncConflict,SyncChoice>?> SyncReviewer(
    IReadOnlyList<SyncConflict> conflicts, CancellationToken token);

public sealed class SyncConflict
{
    public SyncKind Kind { get; }
    public string Name { get; }
    public string Local { get; }
    public string Drive { get; }
    public IReadOnlyList<SyncDifference> Differences { get; }

    SyncConflict(SyncKind kind,string name,string local,string drive,object left,object right)
    {
        Kind=kind;
        Name=name;
        Local=local;
        Drive=drive;
        var a=Fields(left);
        var b=Fields(right);
        Differences=Array.AsReadOnly(a.Keys.Union(b.Keys,StringComparer.Ordinal)
            .Select(key=>new SyncDifference(key,a.GetValueOrDefault(key),b.GetValueOrDefault(key)))
            .Where(d=>d.Local!=d.Drive).OrderBy(d=>d.Field=="UpdatedUtc")
            .Select(d=>DescribeLine(d,a,b)).ToArray());
    }

    // Never infer that two lines are the same product from a reused SKU alone.
    static SyncDifference DescribeLine(SyncDifference diff,Dictionary<string,string> a,Dictionary<string,string> b)
    {
        if(!diff.Field.StartsWith("Items[",StringComparison.Ordinal)) return diff;
        var prefix=diff.Field[..(diff.Field.IndexOf('.')+1)];
        if(!a.TryGetValue(prefix+"Name",out var name)||name!=b.GetValueOrDefault(prefix+"Name")||
            a.GetValueOrDefault(prefix+"Article")!=b.GetValueOrDefault(prefix+"Article")||
            a.GetValueOrDefault(prefix+"Unit")!=b.GetValueOrDefault(prefix+"Unit")) return diff;
        return diff with { ProductName=name, Article=a.GetValueOrDefault(prefix+"Article") };
    }

    public static SyncConflict Invoice(string file,InvoiceType a,InvoiceType b)
    {
        string Caption(InvoiceType bill)=>(a.Number==b.Number&&file.Contains(bill.Number,StringComparison.Ordinal)?"":bill.Number+"   •   ")+
            string.Create(CultureInfo.InvariantCulture,
            $"{bill.Date:dd'/'MM'/'yyyy}   •   {bill.Items.Sum(i=>i.Quantity*i.UnitPrice):0.00} ₾\n{bill.Client.Name}");
        return new(SyncKind.Invoice,file,Caption(a),Caption(b),a,b);
    }

    public static SyncConflict ClientRecord(Client a,Client b) =>
        new(SyncKind.Client,string.IsNullOrWhiteSpace(a.TaxId)?a.Name:a.Name+"   •   "+a.TaxId,a.Name,b.Name,a,b);

    public static SyncConflict CategoryRecord(Category a,Category b) =>
        new(SyncKind.Category,a.Label,$"{a.Label}   •   {a.Color}",$"{b.Label}   •   {b.Color}",a,b);

    public static SyncConflict Price(string client,LastPrice a,LastPrice b) =>
        new(SyncKind.Price,client+"   •   "+a.ProductKey,
            a.Amount.ToString("0.00",CultureInfo.InvariantCulture)+" "+a.Currency,
            b.Amount.ToString("0.00",CultureInfo.InvariantCulture)+" "+b.Currency,a,b);

    // Show every changed property, including order, repeated SKUs, nested
    // contacts, optional fields and bank information. No editable raw XML.
    static Dictionary<string,string> Fields(object value)
    {
        Dictionary<string,string> result=new(StringComparer.Ordinal);
        void Visit(JsonElement node,string path)
        {
            switch (node.ValueKind) {
                case JsonValueKind.Object:
                    foreach(var property in node.EnumerateObject())
                        Visit(property.Value,path.Length==0?property.Name:path+"."+property.Name);
                    break;
                case JsonValueKind.Array:
                    int i=0;
                    foreach(var item in node.EnumerateArray()) Visit(item,$"{path}[{++i}]");
                    break;
                case JsonValueKind.Null: break;
                case JsonValueKind.String when path=="Logo.Data":
                    var png=node.GetBytesFromBase64();
                    result.Add(path,$"PNG • {png.Length} B • {Workspace.Hash(png)[..16]}");
                    break;
                case JsonValueKind.String when path=="Date"&&node.TryGetDateTime(out var date):
                    result.Add(path,date.ToString("dd'/'MM'/'yyyy",CultureInfo.InvariantCulture));
                    break;
                case JsonValueKind.String when path.EndsWith("Utc",StringComparison.Ordinal)&&node.TryGetDateTime(out var time):
                    result.Add(path,time.ToString("dd'/'MM'/'yyyy HH:mm:ss.FFFFFFF",CultureInfo.InvariantCulture));
                    break;
                default: result.Add(path,node.ToString()); break;
            }
        }
        Visit(JsonSerializer.SerializeToElement(value),"");
        if(value is Client client)result["EntityType"]=client.EntityType.ToString();
        return result;
    }
}
