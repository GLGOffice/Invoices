using System.Xml;
using System.Xml.Linq;
using System.Xml.Serialization;
using System.Xml.Schema;
using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Serialization;

namespace GLGOffice.Invoices.Services;
public class Profile
{
    public PartyType Supplier { get; set; } = new();
    public BankDetailsType BankDetails { get; set; } = new();
    public string? Note { get; set; }
}

public class Paths
{
    public string? Catalog { get; set; }
    public string? PdfRoot { get; set; }
}

public static class Documents
{
    public static Stream Asset(string name) => typeof(Documents).Assembly.GetManifestResourceStream("GLGOffice.Invoices.Core." + name) ?? throw new FileNotFoundException(name);
    static XmlReaderSettings Reader(bool invoice)
    {
        var settings = new XmlReaderSettings
        {
            XmlResolver = null,
            DtdProcessing = DtdProcessing.Prohibit,
            MaxCharactersInDocument = 16000000
        };
        if (invoice)
        {
            using var file = Asset("Schemas.V1.xsd");
            using var schema = XmlReader.Create(file);
            settings.Schemas.Add(InvoiceNamespaces.V1, schema);
            settings.ValidationType = ValidationType.Schema;
            settings.ValidationFlags = XmlSchemaValidationFlags.ProcessIdentityConstraints;
        }

        return settings;
    }

    public static T Read<T>(Stream input)
    {
        using var source = XmlReader.Create(input, Reader(false));
        var xml = XDocument.Load(source, LoadOptions.PreserveWhitespace | LoadOptions.SetLineInfo);
        // Schema validation must not normalize the original xs:token text in notes.
        if (typeof(T) == typeof(InvoiceType))
        {
            if (xml.Root?.Name != XName.Get("Invoice", InvoiceNamespaces.V1))
                throw new InvalidDataException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Unknown XML format." : "უცნობი XML ფორმატი."));
            xml.Validate(Reader(true).Schemas, null);
        }

        if(typeof(T)==typeof(ClientBook))
        {
            const string ns="urn:glgoffice:clients:temporary:v1";
            if(xml.Root?.Name!=XName.Get("Clients",ns))throw new InvalidDataException("Invalid Clients.xml");
            var schemas=Reader(true).Schemas;
            schemas.XmlResolver=null;
            using var file=Asset("Schemas.Clients.v1.xsd");
            using var schema=XmlReader.Create(file);
            schemas.Add(ns,schema);
            xml.Validate(schemas,null);
        }
        using var r = xml.CreateReader();
        var value = (T)(new XmlSerializer(typeof(T)).Deserialize(r) ?? throw new InvalidDataException());
        while (r.Read())
        {
        }

        if (value is InvoiceType bill)
            Check(bill);
        return value;
    }

    public static T Load<T>(string file)
    {
        using var stream = File.OpenRead(file);
        return Read<T>(stream);
    }

    public static void Check(InvoiceType bill)
    {
        if (string.IsNullOrWhiteSpace(bill.Number))
            throw new InvalidDataException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Enter an invoice number." : "შეიყვანეთ ნომერი."));
        if (string.IsNullOrWhiteSpace(bill.Supplier.Name) || string.IsNullOrWhiteSpace(bill.Client.Name))
            throw new InvalidDataException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Enter the seller and client names." : "შეავსეთ გამყიდველისა და კლიენტის სახელწოდებები."));
        var b = bill.BankDetails;
        if (new[]
        {
            b.Bank,
            b.BankCode,
            b.Account
        }.Any(string.IsNullOrWhiteSpace))
            throw new InvalidDataException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Enter the bank details." : "შეავსეთ საბანკო რეკვიზიტები."));
        if (bill.Items.Count == 0)
            throw new InvalidDataException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? "Add a product." : "დაამატეთ პროდუქცია."));
        foreach (var i in bill.Items)
            if (string.IsNullOrWhiteSpace(i.Name) || i.Quantity <= 0 || i.UnitPrice < 0 || decimal.Round(i.UnitPrice, 2) != i.UnitPrice)
                throw new InvalidDataException((System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="en" ? $"Row {bill.Items.IndexOf(i) + 1} — Check the name, quantity and price." : $"სტრიქონი {bill.Items.IndexOf(i) + 1} — შეამოწმეთ დასახელება, რაოდენობა და ფასი."));
        _ = bill.Items.Sum(i => i.UnitPrice * i.Quantity);
    }

    public static void Write<T>(string file, T value, bool overwrite=true)
    {
        if (value is InvoiceType invoice)
            Check(invoice);
        var tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var stream = File.Create(tmp))
                new XmlSerializer(typeof(T)).Serialize(stream, value);
            _ = Load<T>(tmp);
            File.Move(tmp, file, overwrite);
        }
        finally
        {
            File.Delete(tmp);
        }
    }

    public static string Serial(string root, DateTime day)
    {
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException(root);
        string path = Path.Combine(root, day.ToString("yyyy"));
        int count = Directory.Exists(path) ? Directory.EnumerateFiles(path).Count(f => Path.GetExtension(f).Equals(".pdf", StringComparison.OrdinalIgnoreCase)) : 0;
        return day.ToString("yy") + (count + 1).ToString("D3");
    }
}
