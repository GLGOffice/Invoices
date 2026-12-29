namespace GLGOffice.Invoices.Forms;

internal sealed class KeyboardGuide : Form
{
    internal KeyboardGuide()
    {
        Text="GLGOffice  —  დახმარება";Icon=Classic.AppIcon;
        Font=Luna.Body;AutoScaleDimensions=new SizeF(96,96);AutoScaleMode=AutoScaleMode.Dpi;
        ClientSize=new Size(662,629);MinimumSize=new Size(580,380);BackColor=Classic.Panel;
        StartPosition=FormStartPosition.CenterParent;MinimizeBox=false;ShowInTaskbar=false;
        var header=new PaneHeader();
        header.Controls.AddRange([PaneHeader.Title("მუშაობა ინვოისებთან"),Classic.Symbol("History")]);
        var note=new Label{Dock=DockStyle.Top,Height=57,Padding=new Padding(10,2,9,2),
            ForeColor=Classic.Ink,BackColor=Classic.Wash,TextAlign=ContentAlignment.MiddleLeft,
            Text="შენახული ინვოისი იხსნება მხოლოდ წასაკითხად. მის შესაცვლელად აირჩიეთ „რედაქტირება“. ახალი ასლისთვის გახსენით ჟურნალი და დააჭირეთ Ctrl+D-ს."};
        var list=new DataGridView{Dock=DockStyle.Fill,ReadOnly=true,MultiSelect=false,RowHeadersVisible=false,
            AllowUserToAddRows=false,AllowUserToDeleteRows=false,AllowUserToResizeRows=false,
            SelectionMode=DataGridViewSelectionMode.FullRowSelect,AccessibleName="კლავიატურის მალსახმობები"};
        Classic.StyleGrid(list);
        list.Columns.Add(new DataGridViewImageColumn{Width=30,Resizable=DataGridViewTriState.False,HeaderText=""});
        list.Columns.Add("key","კლავიშები");list.Columns.Add("action","მოქმედება");
        foreach(DataGridViewColumn c in list.Columns)c.SortMode=DataGridViewColumnSortMode.NotSortable;
        list.Columns[1].Width=166;list.Columns[1].DefaultCellStyle.Font=Classic.Bold;
        list.Columns[2].AutoSizeMode=DataGridViewAutoSizeColumnMode.Fill;
        void Key(string icon,string keys,string label)=>list.Rows.Add(Icons.Get(icon),keys,label);
        Key("New","Ctrl+N","ახალი ინვოისი");
        Key("Open","Ctrl+O","ინვოისის გახსნა");
        Key("Save","Ctrl+S","შენახვა");
        Key("SaveAs","Ctrl+Shift+S","სხვა სახელით შენახვა");
        Key("History","F8","ინვოისების ჟურნალი");
        Key("Client","Ctrl+H","კლიენტის ისტორია");
        Key("Client","F3","კლიენტის არჩევა");
        Key("Preview","Alt+R","სახელის ძიება RS.ge-ზე ან ძიების გაუქმება");
        Key("Bank","F4","კლიენტის ფასები");
        Key("Pick","F2","პროდუქციის არჩევა");
        Key("OK","Space","პროდუქციის მონიშვნა სიაში");
        Key("Add","Ctrl+Insert","სტრიქონის დამატება");
        Key("SaveAs","Ctrl+D","სტრიქონების დუბლირება ან ახალი ასლი ჟურნალიდან");
        Key("Up","Alt+↑  /  Alt+↓","მონიშნული სტრიქონების გადაადგილება");
        Key("Delete","Delete","მონიშნული სტრიქონების წაშლა");
        Key("Pdf","Ctrl+E","PDF ფაილის შექმნა");
        Key("Preview","Ctrl+F2","ბეჭდვის წინ გადახედვა");
        Key("Print","Ctrl+P","ბეჭდვა");
        var foot=new Panel{Dock=DockStyle.Bottom,Height=46,Padding=new Padding(10,8,10,8)};
        var close=Classic.Button("დახურვა","OK",126);
        close.DialogResult=DialogResult.Cancel;close.Dock=DockStyle.Right;CancelButton=close;
        foot.Controls.Add(close);
        Controls.AddRange([list,note,header,foot]);
        Shown+=(_,_)=>list.ClearSelection();
    }
}
