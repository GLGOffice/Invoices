using GLGOffice.Invoices.Services;

namespace GLGOffice.Invoices.Forms;
partial class MainForm
{
    public void EditPrices(Workspace workspace)
    {
        var db=Pricing.InvoiceDirectory.Read(workspace.Cache);
        if(!db.Clients.Records.Any(c=>!c.Archived)){Error("შენახული კლიენტები არ არის.");return;}
        using var dialog=PriceDialog(db,()=>{db.Save(workspace.Cache);workspace.Reload();});
        dialog.ShowDialog(this);
    }
    Form PriceDialog(Pricing.InvoiceDirectory db,Action persist)
    {
        var clients=db.Clients.Records.Where(c=>!c.Archived).OrderBy(c=>c.Name)
            .Select(c=>new{c.Id,Label=c.Name+"   "+c.TaxId}).ToList();
        var dialog=new Form{Text="GLGOffice  —  კლიენტის ფასები",Icon=Classic.AppIcon,Font=Classic.Body,
            AutoScaleDimensions=new SizeF(96,96),AutoScaleMode=AutoScaleMode.Dpi,BackColor=Classic.Panel,
            ClientSize=new(724,416),MinimumSize=new(594,330),ShowInTaskbar=false,MinimizeBox=false,StartPosition=FormStartPosition.CenterParent};
        var header=new PaneHeader();
        var title=PaneHeader.Title("კლიენტის ფასები");
        header.Controls.AddRange([title,Classic.Symbol("Bank")]);
        var line=new Panel{Dock=DockStyle.Top,Height=41,Padding=new Padding(8,8,8,5),BackColor=Classic.Wash};
        var select=new ComboBox{Dock=DockStyle.Fill,AccessibleName="კლიენტი",DropDownStyle=ComboBoxStyle.DropDownList,
            DisplayMember="Label",DataSource=clients};
        line.Controls.AddRange([select,new Label{Text="კლიენტი",Image=Icons.Get("Client"),Dock=DockStyle.Left,Width=106,
            ImageAlign=ContentAlignment.MiddleLeft,TextAlign=ContentAlignment.MiddleRight,Padding=new Padding(0,0,8,0)}]);
        var table=new DataGridView{Dock=DockStyle.Fill,AccessibleName="კლიენტის ფასები",AllowUserToAddRows=false,
            AllowUserToDeleteRows=false,AllowUserToResizeRows=false,RowHeadersWidth=32,
            AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,MultiSelect=false};
        Classic.StyleGrid(table);
        table.Columns.Add("key","პროდუქტი");table.Columns.Add("price","ფასი, ₾");table.Columns.Add("utc","განახლდა (UTC)");
        table.Columns[0].ReadOnly=table.Columns[2].ReadOnly=true;
        table.Columns[0].FillWeight=172;table.Columns[2].FillWeight=130;
        table.Columns[1].DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
        table.Columns[1].DefaultCellStyle.Format="0.00";
        table.Columns[1].DefaultCellStyle.Font=Classic.Bold;
        table.Columns[2].DefaultCellStyle.Format="dd.MM.yyyy  HH:mm";
        foreach(DataGridViewColumn column in table.Columns)column.DefaultCellStyle.Padding=new Padding(6,0,6,0);
        var foot=new Panel{Dock=DockStyle.Bottom,Height=46,Padding=new Padding(8,8,8,8)};
        var add=Classic.Button("არტიკულის დამატება","Add",202);
        var save=Classic.Button("შენახვა","Save",130);
        var cancel=Classic.Button("გაუქმება","Cancel",122);
        add.Dock=DockStyle.Left;save.Dock=cancel.Dock=DockStyle.Right;
        cancel.CausesValidation=false;cancel.DialogResult=DialogResult.Cancel;dialog.CancelButton=cancel;
        foot.Controls.AddRange([add,save,new Panel{Dock=DockStyle.Right,Width=6},cancel]);
        line.TabIndex=0;table.TabIndex=1;foot.TabIndex=2;
        dialog.Controls.AddRange([table,line,header,foot]);
        Guid ClientId()=>clients[select.SelectedIndex].Id;
        void UpdateRows()
        {
            table.Rows.Clear();
            if(select.SelectedIndex<0)return;
            foreach(var p in db.Prices.Records.Where(p=>p.ClientId==ClientId()))
            {
                var label=p.ProductKey.StartsWith("sku:",StringComparison.Ordinal)?p.ProductKey[4..]:p.ProductKey;
                var row=table.Rows[table.Rows.Add(label,p.Amount,p.UpdatedUtc)];
                row.Tag=p;row.Cells[0].ToolTipText=p.ProductKey;
            }
            title.Text=$"კლიენტის ფასები    •    {table.RowCount}";
            table.ClearSelection();
        }
        table.CellValidating+=(_,e)=>{
            if(e.RowIndex<0||e.ColumnIndex!=1)return;
            var row=table.Rows[e.RowIndex];
            if(!decimal.TryParse(e.FormattedValue?.ToString()?.Replace(',','.'),System.Globalization.NumberStyles.AllowDecimalPoint,
                System.Globalization.CultureInfo.InvariantCulture,out var n)||n<0||decimal.Round(n,2)!=n)
            {row.ErrorText="შეამოწმეთ ფასი";e.Cancel=true;return;}
            row.ErrorText="";
            if(row.Tag is Pricing.LastPrice p&&p.Amount!=n){p.Amount=n;p.UpdatedUtc=DateTime.UtcNow;row.Cells[2].Value=p.UpdatedUtc;}
        };
        select.SelectedIndexChanged+=(_,_)=>UpdateRows();
        add.Click+=(_,_)=>{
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
        };
        save.Click+=(_,_)=>{
            if(!table.EndEdit())return;
            try{persist();dialog.DialogResult=DialogResult.OK;dialog.Close();}
            catch(Exception e){MessageBox.Show(dialog,e.Message);}
        };
        dialog.Shown+=(_,_)=>UpdateRows();
        return dialog;
    }
}
