using System.Text;
using System.Text.Json;
using GLGOffice.Clients;
using GLGOffice.Invoices.Pricing;

namespace GLGOffice.Invoices.Services;

// A shared XML file can contain thousands of independent edits. Reconcile by
// stable identity, keeping the linked client/category/price graph valid.
internal sealed class DirectoryComparison
{
    readonly Dictionary<string,string> baseline;
    readonly List<Action<IReadOnlyDictionary<SyncConflict,SyncChoice>>> pending=[];
    internal List<SyncConflict> Conflicts { get; }=[];
    internal InvoiceDirectory Local { get; }=new();
    internal InvoiceDirectory Drive { get; }=new();
    internal byte[] State => JsonSerializer.SerializeToUtf8Bytes(baseline);

    internal DirectoryComparison(InvoiceDirectory local, InvoiceDirectory drive, byte[]? state)
    {
        baseline=state==null ? new() : JsonSerializer.Deserialize<Dictionary<string,string>>(state)
            ?? throw new InvalidDataException("Invalid sync state");
        var names=local.Clients.Records.ToDictionary(c=>c.Id,c=>c.Name);
        Compare(local.Categories.Records,drive.Categories.Records,Local.Categories.Records,Drive.Categories.Records,
            c=>c.Id.ToString("N"),c=>c.UpdatedUtc,SyncConflict.CategoryRecord);
        Compare(local.Clients.Records,drive.Clients.Records,Local.Clients.Records,Drive.Clients.Records,
            c=>c.Id.ToString("N"),c=>c.UpdatedUtc,SyncConflict.ClientRecord);
        Compare(local.Prices.Records,drive.Prices.Records,Local.Prices.Records,Drive.Prices.Records,
            p=>$"{p.ClientId:N}/{p.Currency}/{p.ProductKey}",p=>p.UpdatedUtc,
            (a,b)=>SyncConflict.Price(names[a.ClientId],a,b));
    }

    void Compare<T>(List<T> local,List<T> drive,List<T> left,List<T> right,
        Func<T,string> identity,Func<T,DateTime> timestamp,Func<T,T,SyncConflict> describe) where T:class
    {
        var a=local.ToDictionary(identity);
        var b=drive.ToDictionary(identity);
        // Keep existing order on each side, including when an entire review is skipped.
        var keys=a.Keys.Union(b.Keys).ToArray();
        foreach(var id in keys)
        {
            string key=Workspace.Hash(Encoding.UTF8.GetBytes(typeof(T).Name+"/"+id));
            a.TryGetValue(id,out var x);
            b.TryGetValue(id,out var y);
            var old=baseline.GetValueOrDefault(key);
            var hx=Digest(x);
            var hy=Digest(y);
            void Accept(T winner,string hash)
            {
                a[id]=b[id]=winner;
                baseline[key]=hash;
            }
            if (y==null) Accept(x!,hx!);
            else if (x==null) Accept(y,hy!);
            else if (hx==hy) Accept(timestamp(x)>=timestamp(y)?x:y,hx!);
            else if (old==hx) Accept(y,hy!);
            else if (old==hy) Accept(x,hx!);
            else {
                var conflict=describe(x,y);
                Conflicts.Add(conflict);
                pending.Add(choices=>{
                    switch (choices.GetValueOrDefault(conflict,SyncChoice.Skip)) {
                        case SyncChoice.Local: Accept(x,hx!); break;
                        case SyncChoice.Drive: Accept(y,hy!); break;
                        // Skip retains both versions and their previous baseline.
                    }
                });
            }
        }
        pending.Add(_=>{left.AddRange(a.Values);right.AddRange(b.Values);});
    }

    static string? Digest<T>(T? value) where T:class
    {
        if (value==null) return null;
        if (value is LastPrice price)
            return Workspace.Hash(Encoding.UTF8.GetBytes(price.Amount.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture)));
        var node=JsonSerializer.SerializeToNode(value)!.AsObject();
        // A clock change alone is not a data conflict.
        node.Remove(nameof(Client.UpdatedUtc));
        return Workspace.Hash(JsonSerializer.SerializeToUtf8Bytes(node));
    }

    internal void Resolve(IReadOnlyDictionary<SyncConflict,SyncChoice> choices)
    {
        foreach (var apply in pending) apply(choices);
        Local.Validate();
        Drive.Validate();
    }
}
