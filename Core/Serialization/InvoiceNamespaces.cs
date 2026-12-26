namespace GLGOffice.Invoices.Serialization;

public static class InvoiceNamespaces
{
    public const string V1 = "urn:glgoffice:invoices:v1";

    public static string ToUri(this SchemaVersion version) => version switch
    {
        SchemaVersion.V1 => V1,
        _ => throw new ArgumentOutOfRangeException(nameof(version), version, "Unsupported invoice schema version.")
    };

    public static SchemaVersion FromUri(string uri) => uri switch
    {
        V1 => SchemaVersion.V1,
        _ => throw new ArgumentException($"Unknown invoice schema URI: '{uri}'.", nameof(uri))
    };
}