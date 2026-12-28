using GLGOffice.Invoices.Services;

namespace GLGOffice.Invoices.Forms;

// Both pickers keep the search and commit controls outside the scrolling table.
internal abstract class PickerWindow:Form
{
    internal readonly TextBox Query=new(){Dock=DockStyle.Fill,AccessibleName="ძებნა"};
    internal readonly DataGridView Table=new(){Dock=DockStyle.Fill,AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,
        RowHeadersVisible=false,AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,
        SelectionMode=DataGridViewSelectionMode.FullRowSelect,MultiSelect=false,ReadOnly=true};
    protected readonly Label Title=Classic.Title("");
    protected readonly Panel BottomPane=new(){Dock=DockStyle.Bottom,Height=0};
    protected readonly Button Accept=Classic.Button("არჩევა","OK",153);
    protected readonly Label Info=new(){Dock=DockStyle.Fill,AutoEllipsis=true,ForeColor=Classic.Ink,TextAlign=ContentAlignment.MiddleLeft};
    protected bool binding;
    protected PickerWindow(string title,string hint,string icon)
    {
        Text="GLGOffice  —  "+title;Font=Classic.Body;StartPosition=FormStartPosition.CenterParent;
        AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;BackColor=Classic.Panel;
        ClientSize=new(872,466);MinimumSize=new(705,383);ShowInTaskbar=false;MinimizeBox=false;
        Classic.StyleGrid(Table);Table.AccessibleName=title;
        var band=new InvoiceBand();
        band.Controls.AddRange([Title,new PictureBox{Width=26,Dock=DockStyle.Left,BackColor=Color.Transparent,Image=Icons.Get(icon),SizeMode=PictureBoxSizeMode.CenterImage}]);
        Query.PlaceholderText=hint;
        var filter=new Panel{Dock=DockStyle.Top,BackColor=Classic.Wash,Height=38,Padding=new Padding(7,7,7,6)};
        var reset=Classic.Button("გასუფთავება","Cancel",130);reset.Dock=DockStyle.Right;
        reset.Click+=(_,_)=>{Query.Clear();Query.Focus();};
        filter.Controls.AddRange([Query,new Panel{Width=6,Dock=DockStyle.Right},reset,
            new Label{Image=Icons.Get("Preview"),ImageAlign=ContentAlignment.MiddleLeft,TextAlign=ContentAlignment.MiddleRight,
                Text="ძებნა   ",Width=79,Dock=DockStyle.Left}]);
        var buttons=new Panel{Dock=DockStyle.Bottom,Height=45,Padding=new Padding(8,7,7,7)};
        var close=Classic.Button("გაუქმება","Cancel",122);
        close.DialogResult=DialogResult.Cancel;Accept.DialogResult=DialogResult.OK;
        close.Dock=Accept.Dock=DockStyle.Right;AcceptButton=Accept;CancelButton=close;
        buttons.Controls.AddRange([Info,Accept,new Panel{Width=6,Dock=DockStyle.Right},close]);
        filter.TabIndex=0;Table.TabIndex=1;BottomPane.TabIndex=2;buttons.TabIndex=3;
        Controls.AddRange([Table,BottomPane,buttons,filter,band]);
        Query.TextChanged+=(_,_)=>Filter();
        Query.KeyDown+=(_,e)=>{if(e.KeyData==Keys.Down&&Table.RowCount>0){Table.Focus();e.SuppressKeyPress=true;}};
        Table.SelectionChanged+=(_,_)=>{if(!binding)ChangeSelection();};
        Table.KeyDown+=(_,e)=>{if(e.KeyData==Keys.Enter){e.SuppressKeyPress=true;Accept.PerformClick();}};
        Shown+=(_,_)=>{Filter();Query.Focus();};
    }
    protected override bool ProcessCmdKey(ref Message msg,Keys keys){
        if(keys==(Keys.Control|Keys.F)){Query.Focus();Query.SelectAll();return true;}
        return base.ProcessCmdKey(ref msg,keys);
    }
    protected void Columns(string[] names,int[] weights,int rightFrom){
        for(int i=0;i<names.Length;i++){
            var column=new DataGridViewTextBoxColumn{HeaderText=names[i],FillWeight=weights[i],
                SortMode=DataGridViewColumnSortMode.NotSortable,ReadOnly=true};
            if(i>=rightFrom)column.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleRight;
            column.DefaultCellStyle.Padding=new Padding(3,0,3,0);
            Table.Columns.Add(column);
        }
    }
    protected void Filter(){
        binding=true;Table.SuspendLayout();
        try{Table.Rows.Clear();Populate(Query.Text.Trim());}
        finally{Table.ResumeLayout();binding=false;}
        ChangeSelection();
    }
    protected abstract void Populate(string term);
    protected abstract void ChangeSelection();
}

internal sealed class ProductPicker:PickerWindow
{
    readonly Product[] catalog;
    readonly bool multiple;
    readonly HashSet<int> marked=[];
    readonly CheckBox only=new(){Dock=DockStyle.Left,Width=228,Text="მხოლოდ მონიშნული"};
    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    internal bool OnlyMarked { get=>only.Checked; set=>only.Checked=value; }
    internal Product[] Choice=>marked.Count>0?marked.Order().Select(i=>catalog[i]).ToArray():
        Table.SelectedRows.Cast<DataGridViewRow>().OrderBy(r=>r.Index).Select(r=>catalog[(int)r.Tag!]).ToArray();
    internal ProductPicker(IEnumerable<Product> products,bool many):
        base(many?"პროდუქციის არჩევა":"ვარიანტის არჩევა","არტიკული, დასახელება ან წყარო…","Pick")
    {
        catalog=products.ToArray();multiple=many;Table.MultiSelect=multiple;
        if(many){
            Table.Columns.Add(new DataGridViewCheckBoxColumn{HeaderText="",Width=37,AutoSizeMode=DataGridViewAutoSizeColumnMode.None,
                SortMode=DataGridViewColumnSortMode.NotSortable,Name="მონიშვნა"});
            BottomPane.Height=36;BottomPane.BackColor=Classic.Wash;BottomPane.Padding=new Padding(8,4,8,4);
            var clear=Classic.Button("მონიშვნის მოხსნა","Cancel",179);clear.Dock=DockStyle.Right;
            clear.Click+=(_,_)=>{marked.Clear();if(OnlyMarked)OnlyMarked=false;else Filter();Table.ClearSelection();};
            only.CheckedChanged+=(_,_)=>Filter();
            BottomPane.Controls.AddRange([only,clear]);
            Table.CellClick+=(_,e)=>{if(e.RowIndex>=0&&e.ColumnIndex==0)Toggle(e.RowIndex);};
            Table.KeyDown+=(_,e)=>{
                if(e.KeyData==Keys.Space&&Table.CurrentRow!=null){e.SuppressKeyPress=true;Toggle(Table.CurrentRow.Index);}
            };
        }
        Columns(["არტიკული","დასახელება","ერთეული","წყარო","ფასი, ₾","ნაშთი"],[13,29,11,23,12,11],4);
        Table.CellDoubleClick+=(_,e)=>{
            if(e.RowIndex>=0&&(!multiple||e.ColumnIndex>0)&&marked.Count==0)Accept.PerformClick();
        };
    }
    internal void Toggle(int row){
        var item=Table.Rows[row];int index=(int)item.Tag!;
        if(!marked.Add(index))marked.Remove(index);
        item.Cells[0].Value=marked.Contains(index);
        if(OnlyMarked)Filter();else ChangeSelection();
        if(marked.Count==0)Table.ClearSelection();
    }
    protected override void Populate(string term){
        for(int i=0;i<catalog.Length;i++){
            var product=catalog[i];
            if(only.Checked&&!marked.Contains(i))continue;
            if(term!=""&&!product.Code.Contains(term,StringComparison.OrdinalIgnoreCase)&&
                !product.Name.Contains(term,StringComparison.OrdinalIgnoreCase)&&!product.Source.Contains(term,StringComparison.OrdinalIgnoreCase))continue;
            object[] values=[product.Code,product.Name,product.Unit,product.Source,product.Price.ToString("N2"),product.Available?.ToString("0.###")??"—"];
            if(multiple)values=[marked.Contains(i),..values];
            var row=Table.Rows[Table.Rows.Add(values)];
            row.Tag=i;
            if(product.Available<=0)row.Cells[values.Length-1].Style.BackColor=Classic.Match;
        }
        Title.Text=(multiple?"პროდუქცია":"აირჩიეთ შესაბამისი ვარიანტი")+"    •    "+Table.RowCount+" / "+catalog.Length;
    }
    protected override void ChangeSelection(){
        int count=marked.Count>0?marked.Count:Table.SelectedRows.Count;
        only.Text=$"მხოლოდ მონიშნული ({marked.Count})";
        Accept.Enabled=count>0;only.Enabled=marked.Count>0||OnlyMarked;
        Accept.Text=multiple?$"დამატება ({count})":"არჩევა";
        Accept.AccessibleName=Accept.Text;
        if(Table.Rows.Count==0&&marked.Count==0){Info.Text="პროდუქცია ვერ მოიძებნა";return;}
        Info.Text=!multiple?"შეამოწმეთ დასახელება, ერთეული და წყარო":marked.Count==0?
            "Ctrl / Shift  •  რამდენიმე სტრიქონი      Space  •  მონიშვნა":"დაემატება მხოლოდ მონიშნული პროდუქცია";
    }
}

internal sealed class CustomerPicker:PickerWindow
{
    readonly List<Customer> customers;
    internal readonly ComboBox Addresses=List("მისამართი"),Contacts=List("კონტაქტი");
    static ComboBox List(string label)=>new(){Dock=DockStyle.Fill,AccessibleName=label,DropDownStyle=ComboBoxStyle.DropDownList};
    internal Customer? Selected=>Table.CurrentRow?.Tag as Customer;
    internal CustomerPicker(List<Customer> clients):base("კლიენტები","სახელი, ს/კ, ქალაქი ან ტელეფონი…","Client"){
        customers=clients;
        Columns(["კლიენტი","ს/კ","ქალაქი","ტელეფონი","ფასები"],[34,16,18,20,12],4);
        var panel=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=2,Padding=new Padding(7,6,7,4),BackColor=Classic.Wash};
        panel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,126));panel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        int i=0;
        foreach(var combo in new[]{Addresses,Contacts}){
            panel.RowStyles.Add(new RowStyle(SizeType.Percent,50));
            panel.Controls.Add(new Label{Text=combo.AccessibleName,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,
                ForeColor=Classic.Ink,Image=Icons.Get(i==0?"Browse":"Client"),ImageAlign=ContentAlignment.MiddleRight},0,i);
            panel.Controls.Add(combo,1,i++);
        }
        BottomPane.Height=78;BottomPane.Controls.Add(panel);
        Table.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0)Accept.PerformClick();};
    }
    protected override void Populate(string term){
        foreach(var client in customers){
            var p=client.Party;
            if(!string.Join(" ",p.Name,p.TradeName,p.TaxId,p.Phone,p.City).Contains(term,StringComparison.OrdinalIgnoreCase))continue;
            Table.Rows[Table.Rows.Add(p.Name,p.TaxId??"",p.City??"",p.Phone??"",client.Prices.Count)].Tag=client;
        }
        Title.Text=$"კლიენტები    •    {Table.RowCount} / {customers.Count}";
    }
    protected override void ChangeSelection(){
        Addresses.Items.Clear();Contacts.Items.Clear();
        Accept.Enabled=Addresses.Enabled=Contacts.Enabled=Selected!=null;
        Info.Text=Selected==null?"კლიენტი ვერ მოიძებნა":"არჩეული მონაცემების შეცვლა შესაძლებელია ინვოისში";
        if(Selected is not {} c)return;
        Addresses.Items.Add("ძირითადი  •  "+string.Join(", ",new[]{c.Party.City,c.Party.Address}.Where(s=>!string.IsNullOrEmpty(s))));
        Contacts.Items.Add("ძირითადი  •  "+c.Party.Phone);
        foreach(var a in c.Addresses)Addresses.Items.Add($"{a.Label}  •  {a.City}, {a.Address}");
        foreach(var contact in c.Contacts)Contacts.Items.Add($"{contact.Label}  •  {contact.Person}  {contact.Phone}  {contact.Email}");
        Contacts.SelectedIndex=Addresses.SelectedIndex=0;
    }
}
