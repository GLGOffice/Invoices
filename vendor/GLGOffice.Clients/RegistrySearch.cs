using HtmlAgilityPack;
using System.Globalization;
using System.Net;

namespace GLGOffice.Clients;

public sealed record RegistryEntity(string TaxId, string Name, string LegalForm, string Status);
public sealed record RegistryPage(IReadOnlyList<RegistryEntity> Rows, int Page, int Total, bool HasNext);

// The public registry paginates using a session cookie. Give each new search
// its own cookie container. No registry HTML is displayed in a web control.
public sealed class RegistrySearch : IDisposable
{
    const string Endpoint = "https://enreg.reestri.gov.ge/main.php";
    readonly HttpClient client;
    int current;
    bool more;
    static bool English => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en";
    public RegistrySearch(HttpMessageHandler? handler = null)
    {
        client = new HttpClient(handler ?? new HttpClientHandler { AllowAutoRedirect=false }) {
            Timeout=TimeSpan.FromSeconds(18), MaxResponseContentBufferSize=1024*1024
        };
        client.DefaultRequestHeaders.Referrer=new Uri(Endpoint+"?m=new_index");
    }

    public static bool IsTaxId(string id) => id.Length is 9 or 11 && id.All(char.IsAsciiDigit);

    public async Task<RegistryPage> FindAsync(string query, CancellationToken token=default)
    {
        query=query.Trim();
        bool number=query.All(char.IsAsciiDigit);
        if(query.Length is <2 or >200 || number&&!IsTaxId(query))
            throw new ArgumentException(English?"Enter a name or a 9- or 11-digit ID.":"შეიყვანეთ სახელი ან 9 ან 11 ციფრიანი კოდი.");
        current=0;
        return await ReadPageAsync(1,new(){
            ["s_legal_person_idnumber"]=number?query:"",
            ["s_legal_person_name"]=number?"":query,
            ["s_legal_person_form"]="0"
        },token).ConfigureAwait(false);
    }
    public Task<RegistryPage> GoToAsync(int page, CancellationToken token=default)
    {
        if(current==0||page<1||Math.Abs(page-current)!=1||page>current&&!more)
            throw new ArgumentOutOfRangeException(nameof(page));
        return ReadPageAsync(page,new(){["p"]=page.ToString(CultureInfo.InvariantCulture)},token);
    }

    async Task<RegistryPage> ReadPageAsync(int page, Dictionary<string,string> fields,CancellationToken token)
    {
        fields["c"]="search";
        fields["m"]="find_legal_persons";
        using var form=new FormUrlEncodedContent(fields);
        using var response=await client.PostAsync(Endpoint,form,token).ConfigureAwait(false);
        response.EnsureSuccessStatusCode();
        var html=await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
        token.ThrowIfCancellationRequested();
        var results=Parse(html,page);
        current=page;
        more=results.HasNext;
        return results;
    }
    static RegistryPage Parse(string html,int page)
    {
        var doc=new HtmlDocument { OptionMaxNestedChildNodes=100 };
        doc.LoadHtml(html);
        static string Value(HtmlNode? cell)=>string.Join(" ",WebUtility.HtmlDecode(cell?.InnerText??"")
            .Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries));
        static InvalidDataException Invalid()=>new(English?"Registry results unavailable. Try a new search.":
            "რეესტრის პასუხი მიუწვდომელია. სცადეთ ხელახლა.");
        var table=doc.DocumentNode.SelectSingleNode("//table[contains(@class,'main_tbl')]");
        var headers=table?.SelectNodes("./thead/tr/th");
        if(table==null||headers?.Count!=6||Value(headers[1])!="საიდენტიფიკაციო კოდი"||
            Value(headers[3])!="დასახელება"||Value(headers[5])!="სტატუსი")throw Invalid();
        var count=table.SelectSingleNode("following-sibling::div[1]//strong");
        if(count==null||!int.TryParse(Value(count),out int total)||total<0||
            !Value(count.ParentNode).EndsWith("გვერდი "+page,StringComparison.Ordinal))throw Invalid();
        var rows=new List<RegistryEntity>();
        foreach(var tr in table.SelectNodes("./tbody/tr")??throw Invalid()){
            var cells=tr.SelectNodes("./td")??throw Invalid();
            if(total==0&&cells.Count==1&&Value(cells[0])=="ჩანაწერები არ მოიძებნა")continue;
            if(cells.Count!=6||total==0)throw Invalid();
            // Prefer the organization identifier. Never copy an unrelated personal number.
            var id=Value(cells[1]);
            if(id=="")id=Value(cells[2]);
            var name=Value(cells[3]);
            if(!IsTaxId(id)||name.Length==0)continue;
            rows.Add(new(id,name,Value(cells[4]),Value(cells[5])));
        }
        if(total>0&&rows.Count==0)throw Invalid();
        bool next=doc.DocumentNode.SelectSingleNode($"//a[@onclick='legal_person_paginate({page+1})']")!=null;
        return new RegistryPage(rows,page,total,next);
    }
    public void Dispose()=>client.Dispose();
}
