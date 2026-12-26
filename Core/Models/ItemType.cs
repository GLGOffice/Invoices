using System.ComponentModel.DataAnnotations;
using System.Xml.Serialization;
using GLGOffice.Invoices.Serialization;
using GLGOffice.Shared.Attributes;

namespace GLGOffice.Invoices.Models;

[XmlType(TypeName = "ItemType", Namespace = InvoiceNamespaces.V1)]
public partial class ItemType
{
    [NonEmptyString]
    [XmlElement("Article")]
    public string? Article { get; set; }

    [Required, NonEmptyString]
    [XmlElement("Name")]
    public string Name { get; set; } = string.Empty;

    [NonEmptyString]
    [XmlElement("Unit")]
    public string? Unit { get; set; }

    [Required, PositiveDecimal]
    [XmlElement("Quantity")]
    public decimal Quantity { get; set; }

    [Required, PositiveDecimal(AllowZero = true)]
    [XmlElement("UnitPrice")]
    public decimal UnitPrice { get; set; }
}