using System.Globalization;
using GLGOffice.Invoices.Models;

namespace GLGOffice.Invoices.Services;

public static class InvoiceAmounts
{
    // Keep fractional line amounts visible. Round once per invoice, as in
    // the worksheet, before aggregating payable totals in the register.
    public static string Line(decimal value)=>value.ToString("#,0.00##########################",CultureInfo.InvariantCulture);
    public static decimal Payable(decimal subtotal)=>decimal.Round(subtotal,2,MidpointRounding.AwayFromZero);
    public static decimal Total(InvoiceType bill)=>Payable(bill.Items.Sum(i=>i.Quantity*i.UnitPrice));
}
