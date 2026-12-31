using GLGOffice.Clients;
using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Services;
using GLGOffice.Invoices.Presentation;

namespace GLGOffice.Invoices.Forms;
partial class MainForm
{
    static string LookupLabel=>Luna.LookupLabel;
    static string CancelLookupLabel=>Luna.CancelLookupLabel;
    readonly Button rs=new RaisedButton{TextImageRelation=TextImageRelation.ImageBeforeText,
        UseVisualStyleBackColor=true,Font=Classic.Body,UseMnemonic=false};
    readonly Image lookupIcon=Icons.Get("Find"),cancelIcon=Icons.Get("Cancel");
    CancellationTokenSource? lookupRequest;
    void UpdateLookupButton()
    {
        bool busy=lookupRequest!=null;
        Luna.LookupState(rs,busy,busy?cancelIcon:lookupIcon,hints);
    }
    void ActivateLookup()
    {
        if(!rs.Enabled)return;
        workspace.ScrollControlIntoView(rs);
        rs.Focus();
        rs.PerformClick();
    }
    Func<string,CancellationToken,Task<TaxpayerInfo>> lookupTaxpayer=new TaxpayerLookup().GetAsync;
    async Task FetchTaxpayer()
    {
        if(!rs.Enabled)return;
        if(lookupRequest!=null){lookupRequest.Cancel();return;}
        var id=fields["CTaxId"].Text;
        var original=fields["CName"].Text;
        using var cancel=lookupRequest=new();
        UpdateLookupButton();
        try
        {
            bool Stale()=>IsDisposed||protectedInvoice||cancel.IsCancellationRequested||!rs.Enabled||
                id!=fields["CTaxId"].Text||original!=fields["CName"].Text;
            var info=await lookupTaxpayer(id,cancel.Token);
            if(Stale()||info.TaxId!=id.Trim())return;
            var review=TaxpayerReview.ForInvoice(original,info);
            using var dialog=new TaxpayerDialog(review,key=>Icons.Get(key),Classic.AppIcon);
            if(dialog.ShowDialog(this)==DialogResult.OK&&!Stale()&&review.Rows[0].CanImport)
                fields["CName"].Text=info.FullName;
        }
        catch(Exception ex){if(!IsDisposed&&!cancel.IsCancellationRequested)Error(ex.Message);}
        finally{lookupRequest=null;if(!IsDisposed)UpdateLookupButton();}
    }
    void FindRegisteredClient()
    {
        if(protectedInvoice||!rs.Enabled)return;
        lookupRequest?.Cancel();
        var original=CurrentClient();
        using var picker=new RegistryDialog(string.IsNullOrWhiteSpace(original.Name)?original.TaxId??"":original.Name,
            key=>Icons.Get(key),Classic.AppIcon);
        if(picker.ShowDialog(this)!=DialogResult.OK||picker.Accepted is not {} result||protectedInvoice)return;
        var before=fields["CTaxId"].Text.Trim();
        if(before.Length>0&&before!=result.TaxId&&
            !Confirm(L.English?"Replace the client name and ID? Verify the address, phone and prices before saving.":
                "შეიცვალოს კლიენტის სახელი და ს/კ? შენახვამდე გადაამოწმეთ მისამართი, ტელეფონი და ფასები."))return;
        fields["CTaxId"].Text=result.TaxId;
        fields["CName"].Text=result.Name;
    }
    string library="";
    Button serial=null!;
    public void Lock(bool value)
    {
        foreach(var t in fields.Values)t.ReadOnly=value;
        lookupRequest?.Cancel();
        rs.Enabled=actions.Enabled=date.Enabled=serial.Enabled=!value;
        grid.ReadOnly=value;
        if(!value)foreach(DataGridViewColumn column in grid.Columns)column.ReadOnly=column.Index==5;
        grid.ContextMenuStrip!.Enabled=!value;
        foreach(var c in new[]{Command.Save,Command.SaveAs,Command.Profile,Command.Clients,Command.Prices})buttons[c].Enabled=!value;
        protectedInvoice=value;UpdateHeader();
    }
    public void DirectoryPath(string path)
    {
        library=path;
        var provider=buttons[Command.Cloud];
        provider.ToolTipText=provider.Text+Environment.NewLine+path;
    }
    public PartyType CurrentClient()=>new(){Name=fields["CName"].Text.Trim(),TaxId=fields["CTaxId"].Text.Trim()};
    public void ChooseClient(List<Customer> clients)
    {
        if(clients.Count==0){Error(L.NoSavedClients);return;}
        using var picker=new CustomerPicker(clients);
        if(picker.ShowDialog(this)!=DialogResult.OK||picker.Selected is not {} client)return;
        lookupRequest?.Cancel();
        ApplyClient(client,picker.Addresses.SelectedIndex,picker.Contacts.SelectedIndex);
    }
    void ApplyClient(Customer client,int address,int contact)
    {
        var party=client.Party;
        var a=client.Addresses.ElementAtOrDefault(address-1);
        var c=client.Contacts.ElementAtOrDefault(contact-1);
        string?[] values=[party.TradeName,party.Name,party.TaxId,a?.City??party.City,a?.Address??party.Address,c?.Phone??party.Phone];
        for(int i=0;i<6;i++)fields["C"+PartyKeys[i]].Text=values[i];
        if(grid.RowCount>0&&Confirm(L.ApplyTheClientSLatestPricesTo))
            foreach(DataGridViewRow r in grid.Rows)
                if(client.Prices.Find(x=>x.Key==stock.PriceKey(Value(r,0),Value(r,1),Value(r,2))) is Price price)
                    r.Cells[4].Value=price.Amount;
    }
    public void Manage(Workspace store)
    {
        cloud.Manage(this,store,key=>Icons.Get(key),SyncConflictDialog.Review);
    }
}
