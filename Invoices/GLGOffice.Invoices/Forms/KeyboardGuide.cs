namespace GLGOffice.Invoices.Forms;

internal sealed class KeyboardGuide : Form
{
    internal KeyboardGuide()
    {
        Text=L.GLGOfficeHelp;Icon=Classic.AppIcon;
        Font=Luna.Body;AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(662,681);MinimumSize=new Size(580,380);BackColor=Classic.Panel;
        StartPosition=FormStartPosition.CenterParent;MinimizeBox=false;ShowInTaskbar=false;
        var header=new PaneHeader();
        header.Controls.AddRange([PaneHeader.Title(L.WorkingWithInvoices),Classic.Symbol("Keyboard")]);
        var note=new Label{Dock=DockStyle.Top,Height=57,Padding=new Padding(10,2,9,2),
            ForeColor=Classic.Ink,BackColor=Classic.Wash,TextAlign=ContentAlignment.MiddleLeft,
            Text=L.InvoiceGuide};
        var list=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,MultiSelect=false,RowHeadersVisible=false,
            AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,
            SelectionMode=DataGridViewSelectionMode.FullRowSelect,AccessibleName=L.KeyboardShortcuts};
        Classic.StyleGrid(list);
        list.Columns.Add(new DataGridViewImageColumn{Width=30,Resizable=DataGridViewTriState.False,HeaderText=""});
        list.Columns.Add("key",L.Keys);list.Columns.Add("action",L.Action);
        foreach(DataGridViewColumn c in list.Columns)c.SortMode=DataGridViewColumnSortMode.NotSortable;
        list.Columns[1].Width=166;list.Columns[1].DefaultCellStyle.Font=Classic.Bold;
        list.Columns[2].AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;
        void Key(string icon,string keys,string label)=>list.Rows.Add(Icons.Get(icon),keys,label);
        Key("New","Ctrl+N",L.NewInvoice);
        Key("Open","Ctrl+O",L.OpenInvoice);
        Key("Save","Ctrl+S",L.Save);
        Key("SaveAs","Ctrl+Shift+S",L.SaveAs);
        Key("Register","F8",L.InvoiceRegister);
        Key("Time","Ctrl+H",L.ClientHistory);
        Key("Client","F3",L.ChooseClient);
        Key("World","Alt+G",RegistryDialog.Hint);
        Key("Find","Alt+R",L.FindANameOnRSGeOrLabel);
        Key("Bank","F4",L.ClientPrices);
        Key("Pick","F2",L.ChooseProducts);
        Key("OK","Space",L.CheckProductsInTheList);
        Key("Add","Ctrl+Insert",L.AddALineItem);
        Key("DuplicateRows","Ctrl+D",L.DuplicateRowsOrCreateACopyFrom);
        Key("Up","Alt+↑  /  Alt+↓",L.MoveSelectedRows);
        Key("Delete","Delete",L.DeleteSelectedRows);
        Key("Pdf","Ctrl+E",L.ExportPDF);
        Key("Preview","Ctrl+F2",L.PrintPreview);
        Key("Print","Ctrl+P",L.Print);
        Key("World","Alt+L",L.SwitchLanguage);
        var foot=new Panel{Dock=DockStyle.Bottom,Height=46,Padding=new Padding(10,8,10,8)};
        var close=Classic.Button(L.Close,"OK",126);
        close.DialogResult=DialogResult.Cancel;close.Dock=DockStyle.Right;CancelButton=close;
        foot.Controls.Add(close);
        Controls.AddRange([list,note,header,foot]);
        Shown+=(_,_)=>list.ClearSelection();
    }
}
