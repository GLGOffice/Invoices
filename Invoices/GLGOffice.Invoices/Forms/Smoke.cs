using GLGOffice.Invoices.Presentation;
using GLGOffice.Invoices.Models;

namespace GLGOffice.Invoices.Forms;

partial class MainForm
{
    bool checking;
    internal void VerifyEditor()
    {
        checking=true;
        Show();
        Display(new InvoiceType{Number="00007",Supplier=new(){TradeName="GLGOffice",Name="Demo Supply",City="თბილისი"},BankDetails=new(){Bank="Demo Bank",BankCode="TEST",Account="DEMO"},Client=new(){Name="სატესტო კლიენტი"},
            Items=[new ItemType{Article="007",Name="Test",Quantity=2,UnitPrice=3.25m}]});
        Lock(true);
        for(int index=appearance.Items.Count-1;index>=0;index--)
        {
            appearance.SelectedIndex=index;
            PerformLayout();
            Application.DoEvents();
            var value=ReadInvoice();
            if(!grid.ReadOnly || !fields["CName"].ReadOnly || rs.Enabled || date.Enabled || serial.Enabled ||
                value.Number!="00007" || value.Client.Name!="სატესტო კლიენტი" ||
                value.Items.Single().UnitPrice!=3.25m)
                throw new InvalidOperationException("Theme switch changed document or edit protection.");
            foreach(var pair in overlays)
                if(!sheet.ClientRectangle.Contains(pair.Value.Bounds))
                    throw new InvalidOperationException("Outside editor: "+pair.Key);
            if(buttons[Command.Clients].Placement!=ToolStripItemPlacement.Main||buttons[Command.Prices].Placement!=ToolStripItemPlacement.Main)
                throw new InvalidOperationException("Client commands overflow");
            fields["STradeName"].DeselectAll();
            using var image=new Bitmap(Width,Height);
            DrawToBitmap(image,new Rectangle(Point.Empty,Size));
            image.Save("Invoices-"+theme.Id+".png",System.Drawing.Imaging.ImageFormat.Png);
            if(grid.Bounds.IntersectsWith(overlays["BankTitle"].Bounds))
                throw new InvalidOperationException("Table overlaps payment block.");
        }
        Lock(false);
        if(grid.ReadOnly||fields["CName"].ReadOnly||!grid.Columns[5].ReadOnly)
            throw new InvalidOperationException("Unlock failed.");
        Rows([],[]);
        var client=new Services.Customer{Party=new(){Name="Saved"},Addresses=[new(){City="A",Address="B"}],
            Contacts=[new(){Phone="001"}]};
        ApplyClient(client,1,1);
        fields["CName"].Text="Manual";
        var party=ReadInvoice().Client;
        if(party.Name!="Manual"||party.Phone!="001"||party.Address!="B"||client.Party.Name!="Saved")
            throw new InvalidOperationException("Client preset or manual edit failed.");
        Close();
    }
}
