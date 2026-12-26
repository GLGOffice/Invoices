using GLGOffice.Invoices.Models;
namespace GLGOffice.Invoices.Services;
public interface IInvoiceStorage
{
    InvoiceType Open(string file);
    void Save(string file,InvoiceType invoice);
}
