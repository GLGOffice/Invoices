using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Services;
using GLGOffice.Invoices.Presentation;

namespace GLGOffice.Invoices.Forms;
partial class MainForm
{
    readonly Button rs=new(){Text="RS.ge",AccessibleName="სახელის ძიება ს/კ-ით",Padding=Padding.Empty};
    CancellationTokenSource? lookupRequest;
    async void FetchName(object? sender,EventArgs e)
    {
        if(lookupRequest!=null){lookupRequest.Cancel();return;}
        var id=fields["CTaxId"].Text;
        var original=fields["CName"].Text;
        using var cancel=lookupRequest=new();
        rs.Text="×";
        try
        {
            var name=await new GLGOffice.Clients.TaxpayerLookup().NameAsync(id,cancel.Token);
            if(!IsDisposed&&!cancel.IsCancellationRequested&&rs.Enabled&&id==fields["CTaxId"].Text&&original==fields["CName"].Text
                &&Confirm($"RS.ge • {name}\nგამოვიყენოთ ეს სახელი?"))fields["CName"].Text=name;
        }
        catch(Exception ex){if(!IsDisposed&&!cancel.IsCancellationRequested)Error(ex.Message);}
        finally{lookupRequest=null;if(!IsDisposed)rs.Text="RS.ge";}
    }
    string library="";
    Button serial=null!;
    readonly Button clientPicker=new(){Text="კლიენტის არჩევა",Image=Icons.Get("Client"),TextImageRelation=TextImageRelation.ImageBeforeText};
    public void Lock(bool value)
    {
        foreach(var t in fields.Values)t.ReadOnly=value;
        lookupRequest?.Cancel();
        rs.Enabled=actions.Enabled=date.Enabled=serial.Enabled=clientPicker.Enabled=!value;
        grid.ReadOnly=value;
        if(!value)foreach(DataGridViewColumn column in grid.Columns)column.ReadOnly=column.Index==5;
        grid.ContextMenuStrip!.Enabled=!value;
        foreach(var c in new[]{Command.Save,Command.SaveAs,Command.Profile,Command.Prices})buttons[c].Enabled=!value;
        buttons[Command.EditInvoice].Visible=value;
        buttons[Command.EditInvoice].Text=value?"დაცულია • რედაქტირება":"რედაქტირება";
    }
    public void DirectoryPath(string path)
    {
        library=path;
        buttons[Command.Cloud].ToolTipText=path;
    }
    public PartyType CurrentClient()=>new(){Name=fields["CName"].Text.Trim(),TaxId=fields["CTaxId"].Text.Trim()};
    public void ChooseClient(List<Customer> clients)
    {
        if(clients.Count==0){Error("შენახული კლიენტები არ არის.");return;}
        using var dlg=new Form{Text="კლიენტები",Size=new Size(650,440),StartPosition=FormStartPosition.CenterParent};
        var list=new ListBox{Dock=DockStyle.Fill,DisplayMember="Title",ValueMember="Data"};
        var search=new TextBox{Dock=DockStyle.Top,PlaceholderText="სახელწოდება / ს/კ"};
        var ok=new Button{Dock=DockStyle.Bottom,Height=32,Text="არჩევა",Image=Icons.Get("OK"),TextImageRelation=TextImageRelation.ImageBeforeText,DialogResult=DialogResult.OK};
        var addresses=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Bottom};
        var contacts=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,Dock=DockStyle.Bottom};
        addresses.AccessibleName="მისამართის არჩევა";
        contacts.AccessibleName="კონტაქტის არჩევა";
        list.AccessibleName="შენახული კლიენტები";
        search.AccessibleName="კლიენტის ძებნა";
        list.SelectedValueChanged+=(_,_)=>{
            addresses.Items.Clear();contacts.Items.Clear();
            addresses.Items.Add("ძირითადი მისამართი");
            contacts.Items.Add("ძირითადი კონტაქტი");
            if(list.SelectedValue is Customer selected)
            {
                foreach(var a in selected.Addresses)addresses.Items.Add($"{a.Label} • {a.City}, {a.Address}");
                foreach(var c in selected.Contacts)contacts.Items.Add($"{c.Label} • {c.Person} • {c.Phone}  {c.Email}");
            }
            addresses.SelectedIndex=contacts.SelectedIndex=0;
        };
        void Filter()
        {
            list.DataSource=clients.Where(c=>(c.Party.Name+" "+c.Party.TaxId).Contains(search.Text,StringComparison.OrdinalIgnoreCase))
                .Select(c=>new{Data=c,Title=$"{c.Party.Name}    {c.Party.TaxId}    {c.Party.Phone}    •    {c.Prices.Count} ფასი"}).ToList();

        }
        search.TextChanged+=(_,_)=>Filter();
        list.DoubleClick+=(_,_)=>ok.PerformClick();
        dlg.Controls.AddRange([list,search,addresses,contacts,ok]);dlg.AcceptButton=ok;
        dlg.Shown+=(_,_)=>{Filter();search.Focus();};
        if(dlg.ShowDialog(this)!=DialogResult.OK||list.SelectedValue is not Customer client)return;
        lookupRequest?.Cancel();
        ApplyClient(client,addresses.SelectedIndex,contacts.SelectedIndex);
    }
    void ApplyClient(Customer client,int address,int contact)
    {
        var party=client.Party;
        var a=client.Addresses.ElementAtOrDefault(address-1);
        var c=client.Contacts.ElementAtOrDefault(contact-1);
        string?[] values=[party.TradeName,party.Name,party.TaxId,a?.City??party.City,a?.Address??party.Address,c?.Phone??party.Phone];
        for(int i=0;i<6;i++)fields["C"+PartyKeys[i]].Text=values[i];
        if(grid.RowCount>0&&Confirm("გამოვიყენოთ კლიენტის ბოლო ფასები არსებულ სტრიქონებზე?"))
            foreach(DataGridViewRow r in grid.Rows)
                if(client.Prices.Find(x=>x.Key==stock.PriceKey(Value(r,0),Value(r,1),Value(r,2))) is Price price)
                    r.Cells[4].Value=price.Amount;
    }
    public void Manage(Workspace store)
    {
        cloud.Manage(this,store,key=>Icons.Get(key));
    }
}
