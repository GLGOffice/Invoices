using System.ComponentModel.DataAnnotations;
using System.Xml.Serialization;
using GLGOffice.Invoices.Serialization;
using GLGOffice.Shared.Attributes;

namespace GLGOffice.Invoices.Models;

[XmlType(TypeName = "BankDetailsType", Namespace = InvoiceNamespaces.V1)]
public partial class BankDetailsType
{
    [Required, NonEmptyString]
    [XmlElement("Bank")]
    public string Bank { get; set; } = string.Empty;

    [Required, NonEmptyString]
    [XmlElement("BankCode")]
    public string BankCode { get; set; } = string.Empty;

    [Required, NonEmptyString]
    [XmlElement("Account")]
    public string Account { get; set; } = string.Empty;
}