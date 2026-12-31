using GLGOffice.Invoices.Models;

namespace GLGOffice.Invoices.Services;
public record Product(string Code, string Name, string Unit, decimal Price, decimal? Available=null, string Source="");

public sealed class StockIndex(IEnumerable<Product> products)
{
    readonly ILookup<string,Product> byCode=products.ToLookup(x=>x.Code,StringComparer.OrdinalIgnoreCase);
    public Product[] Matches(string code)=>byCode[code.Trim()].ToArray();
    public bool Shared(string? code)=>code!=null && byCode[code.Trim()].Skip(1).Any();
    public string PriceKey(string? code,string name,string? unit)=>Shared(code)
        ? ClientBook.Sku(null,Uri.EscapeDataString(code!.Trim())+"|"+Uri.EscapeDataString(name.Trim()),unit)
        : ClientBook.Sku(code,name,unit);

    public Dictionary<int,string> Warnings(IEnumerable<ItemType> lines)
    {
        var result=new Dictionary<int,string>();
        var demand=new Dictionary<Product,List<(int index,decimal qty)>>();
        int i=-1;
        foreach(var row in lines)
        {
            i++;
            if(string.IsNullOrWhiteSpace(row.Article))continue;
            var choices=Matches(row.Article);
            if(choices.Length==0)continue;
            if(choices.Length>1)
            {
                choices=choices.Where(p=>string.Equals(p.Name,row.Name.Trim(),StringComparison.OrdinalIgnoreCase)
                    && string.Equals(p.Unit,row.Unit?.Trim()??"",StringComparison.OrdinalIgnoreCase)).ToArray();
                if(choices.Length!=1){result[i]=(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? $"{row.Article} • Multiple products match. Stock unknown." : $"{row.Article} • რამდენიმე პროდუქტი, ნაშთი უცნობია");continue;}
            }
            var item=choices[0];
            if(item.Available==null)continue;
            if(!demand.TryGetValue(item,out var rows))demand[item]=rows=[];
            rows.Add((i,row.Quantity));
        }
        foreach(var (item,rows) in demand)
        {
            decimal requested;
            try { requested=rows.Sum(x=>x.qty); }
            catch(OverflowException)
            {
                foreach(var row in rows)result[row.index]=item.Code+" • "+
                    (System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en"
                        ? "The combined quantity is too large." : "ჯამური რაოდენობა ზედმეტად დიდია.");
                continue;
            }
            if(requested>item.Available)
                foreach(var row in rows)result[row.index]=(System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? $"{item.Code} • {item.Name} — Available {item.Available}, requested {requested} {item.Unit}" : $"{item.Code} • {item.Name} — ნაშთი {item.Available}, მოთხოვნილია {requested} {item.Unit}");
        }
        return result;
    }
}
