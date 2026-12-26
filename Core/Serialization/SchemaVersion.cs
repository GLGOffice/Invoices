using System.Xml.Serialization;

namespace GLGOffice.Invoices.Serialization;

public enum SchemaVersion
{
    [XmlEnum(InvoiceNamespaces.V1)]
    V1 = 1
}