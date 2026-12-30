namespace GLGOffice.Clients;

public enum TaxpayerField
{
    FullName, RegisteredSubject, Status, VatPayer, StartDate,
    NonResident, Mortgage, Sequestration, AdditionalStatus
}

public sealed record TaxpayerRow(TaxpayerField Field, string? Current, string? Incoming)
{
    public bool IsEmpty => string.IsNullOrWhiteSpace(Current);
    public bool CanImport => !string.IsNullOrWhiteSpace(Incoming) &&
        !string.Equals(Current?.Trim(), Incoming, StringComparison.Ordinal);
}

// Keep a snapshot of what the person actually reviewed. The caller owns saving
// and change tracking. Opening or cancelling a review never edits the directory.
public sealed class TaxpayerReview
{
    readonly Client? target;
    public TaxpayerInfo Info { get; }
    public IReadOnlyList<TaxpayerRow> Rows { get; }
    public bool InvoiceOnly => target is null;

    public static TaxpayerReview ForClient(Client client, TaxpayerInfo info)
    {
        if (!RegistrySearch.IsTaxId(info.TaxId) || client.TaxId?.Trim() != info.TaxId) throw Stale();
        return new(client, info, client.Name);
    }

    public static TaxpayerReview ForInvoice(string currentName, TaxpayerInfo info) =>
        new(null, info, currentName);

    TaxpayerReview(Client? client, TaxpayerInfo info, string name)
    {
        target = client;
        Info = info;
        TaxpayerRow Row(TaxpayerField field, string? incoming) =>
            new(field, client is null ? null : FactFor(client, field)?.Value, incoming);
        Rows = Array.AsReadOnly<TaxpayerRow>([
            new(TaxpayerField.FullName, name, info.FullName),
            Row(TaxpayerField.RegisteredSubject, info.RegisteredSubject),
            Row(TaxpayerField.Status, info.Status),
            Row(TaxpayerField.VatPayer, info.VatPayer),
            Row(TaxpayerField.StartDate, info.StartDate),
            Row(TaxpayerField.NonResident, info.NonResident),
            Row(TaxpayerField.Mortgage, info.Mortgage),
            Row(TaxpayerField.Sequestration, info.Sequestration),
            Row(TaxpayerField.AdditionalStatus, info.AdditionalStatus)
        ]);
    }

    static string Key(TaxpayerField field) => "RS.ge." + field;
    static Fact? FactFor(Client client, TaxpayerField field) => client.Metadata.SingleOrDefault(
        x => string.Equals(x.Key.Trim(), Key(field), StringComparison.OrdinalIgnoreCase));
    static InvalidOperationException Stale() => new(
        System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en"
            ? "The client changed. Check against RS.ge again."
            : "კლიენტის მონაცემები შეიცვალა. ხელახლა შეადარეთ RS.ge-ს.");

    public int ApplyTo(Client client, IEnumerable<TaxpayerField> selected)
    {
        if (!ReferenceEquals(client, target) || client.TaxId?.Trim() != Info.TaxId) throw Stale();
        var fields = selected.ToHashSet();
        var changes = Rows.Where(row => fields.Contains(row.Field) && row.CanImport).ToArray();
        // Validate the whole selection before the first write, including existing
        // keys with different casing, and reject any changed destination value.
        foreach (var row in changes)
        {
            var old = row.Field == TaxpayerField.FullName ? client.Name : FactFor(client, row.Field)?.Value;
            if (old != row.Current) throw Stale();
            System.Xml.XmlConvert.VerifyXmlChars(row.Incoming!);
        }
        foreach (var row in changes)
        {
            if (row.Field == TaxpayerField.FullName) client.Name = row.Incoming!;
            else if (FactFor(client, row.Field) is { } existing) existing.Value = row.Incoming!;
            else client.Metadata.Add(new Fact { Key = Key(row.Field), Value = row.Incoming! });
        }
        return changes.Length;
    }
}
