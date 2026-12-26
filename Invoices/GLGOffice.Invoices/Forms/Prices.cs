using GLGOffice.Invoices.Services;

namespace GLGOffice.Invoices.Forms;
partial class MainForm
{
    public void EditPrices(Workspace workspace)
    {
        var db=Pricing.InvoiceDirectory.Read(workspace.Cache);
        var clients=db.Clients.Records.Where(c=>!c.Archived).OrderBy(c=>c.Name)
            .Select(c=>new{c.Id,Label=c.Name+"   "+c.TaxId}).ToList();
        if(clients.Count==0){Error("შენახული კლიენტები არ არის.");return;}
        using var dialog=new Form{Text="კლიენტის ფასები • GEL",ClientSize=new(680,420),StartPosition=FormStartPosition.CenterParent};
        var select=new ComboBox{Dock=DockStyle.Top,AccessibleName="კლიენტი",DropDownStyle=ComboBoxStyle.DropDownList,
            DisplayMember="Label",DataSource=clients};
        var table=new DataGridView{Dock=DockStyle.Fill,AccessibleName="კლიენტის ფასები",AllowUserToAddRows=false,
            AllowUserToDeleteRows=false,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,BackgroundColor=Color.White};
        table.Columns.Add("key","პროდუქტი");table.Columns.Add("price","ფასი ₾");table.Columns.Add("utc","განახლდა UTC");
        table.Columns[0].ReadOnly=table.Columns[2].ReadOnly=true;
        table.Columns[0].FillWeight=180;
        var tools=new ToolStrip{Dock=DockStyle.Bottom};
        dialog.Controls.AddRange([table,select,tools]);
        Guid ClientId()=>clients[select.SelectedIndex].Id;
        void UpdateRows()
        {
            table.Rows.Clear();
            foreach(var p in db.Prices.Records.Where(p=>p.ClientId==ClientId()))
                table.Rows[table.Rows.Add(p.ProductKey,p.Amount,p.UpdatedUtc)].Tag=p;
        }
        table.CellValidating+=(_,e)=>{
            if(e.RowIndex<0||e.ColumnIndex!=1)return;
            var row=table.Rows[e.RowIndex];
            if(!decimal.TryParse(e.FormattedValue?.ToString()?.Replace(',','.'),System.Globalization.NumberStyles.AllowDecimalPoint,
                System.Globalization.CultureInfo.InvariantCulture,out var n)||n<0||decimal.Round(n,2)!=n)
            {row.ErrorText="შეამოწმეთ ფასი";e.Cancel=true;return;}
            row.ErrorText="";
            if(row.Tag is Pricing.LastPrice p&&p.Amount!=n){p.Amount=n;p.UpdatedUtc=DateTime.UtcNow;}
        };
        select.SelectedIndexChanged+=(_,_)=>UpdateRows();
        tools.Items.Add("+ არტიკული",Icons.Get("Add"),(_,_)=>{
            if(!table.EndEdit())return;
            string code=Microsoft.VisualBasic.Interaction.InputBox("არტიკული",dialog.Text).Trim();
            if(code=="")return;
            string key=ClientBook.Sku(code,"",null);
            if(stock.Shared(code))
            {
                var item=ChooseVariant(stock.Matches(code));
                if(item==null)return;
                key=stock.PriceKey(code,item.Name,item.Unit);
            }
            if(db.Prices.Records.Any(p=>p.ClientId==ClientId()&&p.ProductKey==key)){MessageBox.Show(dialog,"უკვე არსებობს");return;}
            db.Prices.Records.Add(new(){ClientId=ClientId(),ProductKey=key,UpdatedUtc=DateTime.UtcNow});
            UpdateRows();table.CurrentCell=table.Rows[table.RowCount-1].Cells[1];table.BeginEdit(true);
        });
        tools.Items.Add("შენახვა",Icons.Get("Save"),(_,_)=>{
            if(!table.EndEdit())return;
            try{db.Save(workspace.Cache);workspace.Reload();dialog.Close();}
            catch(Exception e){MessageBox.Show(dialog,e.Message);}
        });
        UpdateRows();dialog.ShowDialog(this);
    }
}
