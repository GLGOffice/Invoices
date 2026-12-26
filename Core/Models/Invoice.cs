using System.ComponentModel.DataAnnotations;
using System.Xml.Serialization;
using GLGOffice.Invoices.Serialization;
using GLGOffice.Shared.Attributes;

namespace GLGOffice.Invoices.Models;

[XmlRoot(ElementName = "Invoice", Namespace = InvoiceNamespaces.V1)]
[XmlType(TypeName = "InvoiceType", Namespace = InvoiceNamespaces.V1)]
public partial class InvoiceType
{
    [Required]
    [XmlElement("Date", DataType = "date")]
    public DateTime Date { get; set; } = DateTime.Today;

    [Required, NonEmptyString]
    [XmlElement("Number")]
    public string Number { get; set; } = string.Empty;

    [Required]
    [XmlElement("Supplier")]
    public PartyType Supplier { get; set; } = new();

    [Required]
    [XmlElement("Client")]
    public PartyType Client { get; set; } = new();

    [Required, MinLength(1)]
    [XmlArray("Items")]
    [XmlArrayItem("Item")]
    public List<ItemType> Items { get; set; } = new();

    [Required]
    [XmlElement("BankDetails")]
    public BankDetailsType BankDetails { get; set; } = new();

    [NonEmptyString]
    [XmlElement("Note")]
    public string? Note { get; set; }
}