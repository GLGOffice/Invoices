using System.ComponentModel.DataAnnotations;
using System.Xml.Serialization;
using GLGOffice.Invoices.Serialization;
using GLGOffice.Shared.Attributes;

namespace GLGOffice.Invoices.Models;

[XmlType(TypeName = "PartyType", Namespace = InvoiceNamespaces.V1)]
public partial class PartyType
{
    [NonEmptyString]
    [XmlElement("TradeName")]
    public string? TradeName { get; set; }

    [Required, NonEmptyString]
    [XmlElement("Name")]
    public string Name { get; set; } = string.Empty;

    [NonEmptyString]
    [XmlElement("TaxId")]
    public string? TaxId { get; set; }

    [NonEmptyString]
    [XmlElement("City")]
    public string? City { get; set; }

    [NonEmptyString]
    [XmlElement("Address")]
    public string? Address { get; set; }

    [NonEmptyString]
    [XmlElement("Phone")]
    public string? Phone { get; set; }
}