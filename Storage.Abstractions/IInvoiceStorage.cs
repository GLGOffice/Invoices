using GLGOffice.Invoices.Models;
namespace GLGOffice.Invoices.Services;
public interface IInvoiceStorage
{
    InvoiceType Open(string file);
    void Create(string file,InvoiceType invoice);
    void Save(string file,InvoiceType invoice);
}
