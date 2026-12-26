using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Services;
using GLGOffice.Invoices.Presentation;

namespace GLGOffice.Invoices.Forms;
partial class MainForm
{
    string library="";
    Button serial=null!;
    readonly Button clientPicker=new(){Text="კლიენტის არჩევა",Image=Icons.Get("Client"),TextImageRelation=TextImageRelation.ImageBeforeText};
    public void Lock(bool value)
    {
        foreach(var t in fields.Values)t.ReadOnly=value;
        actions.Enabled=date.Enabled=serial.Enabled=clientPicker.Enabled=!value;
        grid.ReadOnly=value;
        if(!value)foreach(DataGridViewColumn column in grid.Columns)column.ReadOnly=column.Index==5;
        grid.ContextMenuStrip!.Enabled=!value;
        foreach(var c in new[]{Command.Save,Command.SaveAs,Command.Profile})buttons[c].Enabled=!value;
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
        var list=new ListBox{Dock=DockStyle.Fill};
        var search=new TextBox{Dock=DockStyle.Top,PlaceholderText="სახელწოდება / ს/კ"};
        var ok=new Button{Dock=DockStyle.Bottom,Height=32,Text="არჩევა",Image=Icons.Get("OK"),TextImageRelation=TextImageRelation.ImageBeforeText,DialogResult=DialogResult.OK};
        void Filter()
        {
            list.DataSource=clients.Where(c=>(c.Party.Name+" "+c.Party.TaxId).Contains(search.Text,StringComparison.OrdinalIgnoreCase))
                .Select(c=>new{Data=c,Title=$"{c.Party.Name}    {c.Party.TaxId}    {c.Party.Phone}    •    {c.Prices.Count} ფასი"}).ToList();
            list.DisplayMember="Title";list.ValueMember="Data";
        }
        search.TextChanged+=(_,_)=>Filter();
        list.DoubleClick+=(_,_)=>ok.PerformClick();
        dlg.Controls.AddRange([list,search,ok]);dlg.AcceptButton=ok;
        dlg.Shown+=(_,_)=>{Filter();search.Focus();};
        if(dlg.ShowDialog(this)!=DialogResult.OK||list.SelectedValue is not Customer client)return;
        var party=client.Party;
        string?[] values=[party.TradeName,party.Name,party.TaxId,party.City,party.Address,party.Phone];
        for(int i=0;i<6;i++)fields["C"+PartyKeys[i]].Text=values[i];
        if(grid.RowCount>0&&Confirm("გამოვიყენოთ კლიენტის ბოლო ფასები არსებულ სტრიქონებზე?"))
            foreach(DataGridViewRow r in grid.Rows)
                if(client.Prices.Find(x=>x.Key==ClientBook.Sku(Value(r,0),Value(r,1),Value(r,2))) is Price price)
                    r.Cells[4].Value=price.Amount;
    }
    public void Manage(Workspace store)
    {
        cloud.Manage(this,store,key=>Icons.Get(key));
    }
}
