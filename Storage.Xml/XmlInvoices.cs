using GLGOffice.Invoices.Models;
namespace GLGOffice.Invoices.Services;
public sealed class XmlInvoices : IInvoiceStorage
{
    public InvoiceType Open(string file)=>Documents.Load<InvoiceType>(file);
    public void Save(string file,InvoiceType invoice)=>Documents.Write(file,invoice);
}
