using GLGOffice.Invoices.Models;

namespace GLGOffice.Invoices.Forms;

partial class MainForm
{
    bool checking;
    internal void VerifyEditor()
    {
        checking=true;
        Show();
        Display(new InvoiceType{Number="00007",Client=new(){Name="სატესტო კლიენტი"},
            Items=[new ItemType{Article="007",Name="Test",Quantity=2,UnitPrice=3.25m}]});
        Lock(true);
        for(int index=appearance.Items.Count-1;index>=0;index--)
        {
            appearance.SelectedIndex=index;
            PerformLayout();
            Application.DoEvents();
            var value=ReadInvoice();
            if(!grid.ReadOnly || !fields["CName"].ReadOnly || date.Enabled || serial.Enabled ||
                value.Number!="00007" || value.Client.Name!="სატესტო კლიენტი" ||
                value.Items.Single().UnitPrice!=3.25m)
                throw new InvalidOperationException("Theme switch changed document or edit protection.");
            foreach(var pair in overlays)
                if(!sheet.ClientRectangle.Contains(pair.Value.Bounds))
                    throw new InvalidOperationException("Outside editor: "+pair.Key);
            if(grid.Bounds.IntersectsWith(overlays["BankTitle"].Bounds))
                throw new InvalidOperationException("Table overlaps payment block.");
        }
        Lock(false);
        if(grid.ReadOnly||fields["CName"].ReadOnly||!grid.Columns[5].ReadOnly)
            throw new InvalidOperationException("Unlock failed.");
        Close();
    }
}
