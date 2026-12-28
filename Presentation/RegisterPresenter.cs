using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Services;

namespace GLGOffice.Invoices.Presentation;

public sealed record RegisterPick(ArchivedInvoice Entry,bool Copy);
public sealed class RegisterPresenter(string folder, PartyType client, bool history, string? current)
{
    public bool HasClient => !string.IsNullOrWhiteSpace(client.TaxId)||!string.IsNullOrWhiteSpace(client.Name);
    public string ClientName => string.IsNullOrWhiteSpace(client.Name)?client.TaxId??"":client.Name;
    public bool History => history&&HasClient;
    public string? CurrentFile => current;
    public ArchiveResult Scan(CancellationToken token)=>InvoiceArchive.Scan(folder,token);
    public static bool MatchesItem(ItemType item,string query)=>
        !string.IsNullOrWhiteSpace(query)&&(Contains(item.Name,query.Trim())||Contains(item.Article,query.Trim()));
    static bool Contains(string? value,string term)=>value?.Contains(term,StringComparison.OrdinalIgnoreCase)==true;
    public ArchivedInvoice[] Filter(IEnumerable<ArchivedInvoice> entries,string query,bool clientOnly,
        DateTime? start,DateTime? end,int column=0,bool descending=true)
    {
        string term=query.Trim();
        bool Match(ArchivedInvoice entry){
            var b=entry.Bill;
            if(clientOnly&&(!HasClient||ClientBook.Key(b.Client)!=ClientBook.Key(client)))return false;
            if(start.HasValue&&b.Date.Date<start.Value.Date||end.HasValue&&b.Date.Date>end.Value.Date)return false;
            return term==""||Contains(b.Number,term)||Contains(b.Client.Name,term)||Contains(b.Client.TaxId,term)
                ||Contains(b.Client.TradeName,term)||Contains(entry.FileName,term)||b.Items.Any(i=>MatchesItem(i,term));
        }
        object Key(ArchivedInvoice row)=>column switch{
            1=>row.Bill.Number,2=>row.Bill.Client.Name,3=>row.Bill.Client.TaxId??"",
            4=>row.Bill.Items.Count,5=>row.Amount,_=>row.Bill.Date
        };
        var results=entries.Where(Match);
        return (descending?results.OrderByDescending(Key):results.OrderBy(Key))
            .ThenByDescending(x=>x.Bill.Date).ThenBy(x=>x.FileName,StringComparer.OrdinalIgnoreCase).ToArray();
    }
}
