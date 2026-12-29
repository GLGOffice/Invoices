using System.Globalization;
using System.IO.Compression;
using System.Xml.Linq;
using System.Text.Json.Serialization;

namespace GLGOffice.Invoices.Services;
public static class Warehouse
{
    static readonly string[] Order = ["Imported", "Imported_Inactive", "Berdia", "Berdia_Inactive", "Domestic", "Domestic_Inactive", "SpareParts"];
    static readonly XNamespace S = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    static int Column(string address)
    {
        int n = 0;
        foreach (char c in address.TakeWhile(char.IsAsciiLetterUpper))
            n = checked(n * 26 + c - 'A' + 1);
        return n;
    }

    public static List<Product> Read(string file)
    {
        using var stream = File.Open(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        return Read(stream);
    }
    public static List<Product> Read(Stream stream)
    {
        using var zip = new ZipArchive(stream,ZipArchiveMode.Read,true);
        XElement Xml(string path)
        {
            using var input = (zip.GetEntry(path) ?? throw new InvalidDataException(path)).Open();
            return XElement.Load(input);
        }

        string Text(XElement e) => string.Concat(e.Descendants(S + "t").Select(t => t.Value));
        string[] strings = zip.GetEntry("xl/sharedStrings.xml") == null ? [] : Xml("xl/sharedStrings.xml").Elements(S + "si").Select(Text).ToArray();
        string Value(XElement cell)
        {
            string v = (string? )cell.Element(S + "v") ?? "";
            return ((string? )cell.Attribute("t") switch
            {
                "s" => strings[int.Parse(v)],
                "inlineStr" => Text(cell),
                "e" => throw new InvalidDataException(cell.Attribute("r") + " " + v),
                _ => v
            }).Trim();
        }

        var tables = new Dictionary<string, List<Product>>(StringComparer.OrdinalIgnoreCase);
        foreach (var sheet in zip.Entries.Where(e => e.FullName.StartsWith("xl/worksheets/") && e.Name.EndsWith(".xml")))
        {
            string rel = "xl/worksheets/_rels/" + sheet.Name + ".rels";
            if (zip.GetEntry(rel) == null)
                continue;
            XElement? rows = null;
            foreach (var link in Xml(rel).Elements().Where(l => ((string? )l.Attribute("Type"))?.EndsWith("/table") == true))
            {
                var uri = new Uri(new Uri("https://local/" + sheet.FullName), (string)link.Attribute("Target")!);
                var table = Xml(Uri.UnescapeDataString(uri.AbsolutePath.TrimStart('/')));
                string name = (string)table.Attribute("displayName")!;
                if (!Order.Contains(name, StringComparer.OrdinalIgnoreCase) && name != "Products")
                    continue;
                var range = ((string)table.Attribute("ref")!).Split(':');
                int first = int.Parse(range[0].TrimStart("ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray()));
                int last = int.Parse(range[^1].TrimStart("ABCDEFGHIJKLMNOPQRSTUVWXYZ".ToCharArray()));
                var columns = table.Descendants(S + "tableColumn").Select(c => ((string)c.Attribute("name")!).Trim()).ToList();
                int Index(params string[] titles)
                {
                    int i = columns.FindIndex(titles.Contains);
                    if (i < 0)
                        throw new InvalidDataException(name + " / " + titles[0]);
                    return Column(range[0]) + i;
                }

                int sku = Index("არტიკული"), title = Index("დასახელება"), unit = Index("ერთეული", "ზომის ერთეული"), price = Index("სარეალიზაციო ფასი", "ერთეულის ფასი");
                int stock = columns.FindIndex(x => x is "ნაშთი" or "ნაშთი საწყობში" or "რაოდენობა" or "ხელმისაწვდომი რაოდენობა" or "მიმდინარე ნაშთი" or "Stock" or "Available");
                int available = stock < 0 ? -1 : Column(range[0]) + stock;
                var list = tables[name] = [];
                rows ??= Xml(sheet.FullName).Element(S + "sheetData")!;
                foreach (var row in rows.Elements(S + "row"))
                {
                    int r = (int)row.Attribute("r")!;
                    if (r <= first || r > last - ((int? )table.Attribute("totalsRowCount") ?? 0))
                        continue;
                    var cells = row.Elements(S + "c").ToDictionary(c => Column((string)c.Attribute("r")!));
                    string Get(int i) => cells.TryGetValue(i, out var c) ? Value(c) : "";
                    string code = Get(sku);
                    if (code is "" or "ჯამი")
                        continue;
                    if (!decimal.TryParse(Get(price).Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out decimal p))
                        throw new InvalidDataException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? $"{name} / {code} — No price available. Save the workbook in Excel." : $"{name} / {code} — ფასი მიუწვდომელია. შეინახეთ Excel-ში."));
                    decimal? qty = cells.TryGetValue(available, out var cell) && (string?)cell.Attribute("t") != "e"
                        && decimal.TryParse(Value(cell).Replace(',', '.'),NumberStyles.Float,CultureInfo.InvariantCulture,out var n) ? n : null;
                    list.Add(new(code, Get(title), Get(unit), p, qty, $"{name} / {r}"));
                }
            }
        }

        string[] sources = Order.Any(tables.ContainsKey) ? Order : ["Products"];
        var products = sources.Where(tables.ContainsKey).SelectMany(n => tables[n]).ToList();
        if (products.Count == 0)
            throw new InvalidDataException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "No products found." : "პროდუქცია ვერ მოიძებნა."));
        return products;
    }
}
