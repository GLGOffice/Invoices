using GLGOffice.Invoices.Services;

namespace GLGOffice.Invoices.Forms;

internal sealed partial class SyncConflictDialog
{
    internal readonly DataGridView Details=new(){
        Dock=DockStyle.Fill,ReadOnly=true,AllowUserToAddRows=false,AllowUserToDeleteRows=false,
        AllowUserToResizeRows=false,MultiSelect=false,SelectionMode=DataGridViewSelectionMode.CellSelect,
        RowHeadersVisible=false,AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.AllCellsExceptHeaders,
        AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill,ClipboardCopyMode=DataGridViewClipboardCopyMode.EnableWithoutHeaderText,
        Font=Luna.Body,StandardTab=true
    };
    readonly Label detailTitle=PaneHeader.Title("");
    readonly Label decision=new(){Dock=DockStyle.Right,Width=240,TextAlign=ContentAlignment.MiddleRight,
        Font=Luna.Toolbar,BackColor=Color.Transparent};

    Panel CreateDetails()
    {
        var panel=new Panel { Dock=DockStyle.Bottom,Height=154,TabIndex=1,Padding=new Padding(0,5,0,0) };
        var caption=new PaneHeader(true){Height=30};
        caption.Controls.AddRange([detailTitle,Symbol("Find"),decision]);
        Details.AccessibleName=T("Changed fields","შეცვლილი ველები");
        Classic.StyleGrid(Details);
        Details.DefaultCellStyle.WrapMode=DataGridViewTriState.True;
        Details.DefaultCellStyle.Padding=new Padding(4,3,4,3);
        Details.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleLeft;
        foreach(string title in new[]{T("Changed field","შეცვლილი ველი"),T("Local","ლოკალური"),"Google Drive"})
            Details.Columns.Add(new DataGridViewTextBoxColumn{HeaderText=title,SortMode=DataGridViewColumnSortMode.NotSortable});
        // Long product names share this column with the translated field label.
        Details.Columns[0].FillWeight=110;
        panel.Controls.AddRange([Details,caption]);
        return panel;
    }

    void SelectRow(int number)
    {
        active=number;
        for(int i=0;i<captions.Count;i++) {
            bool selected=page*pageSize+i==number;
            var label=captions[i];
            label.Font=selected?Luna.Bold:Luna.Body;
            label.BackColor=selected?(Luna.Contrast?SystemColors.Highlight:Luna.PanelColor):Rows[i].BackColor;
            label.ForeColor=selected&&Luna.Contrast?SystemColors.HighlightText:Luna.Ink;
        }
        ShowDetails();
    }

    void ShowDetails()
    {
        if(active<0) return;
        var row=conflicts[active];
        var commands=Rows[active%pageSize];
        detailTitle.Text=KindName(row.Kind)+"   •   "+row.Name;
        hints.SetToolTip(detailTitle,detailTitle.Text);
        decision.Text=Choice(row) switch {
            SyncChoice.Local=>T("Local → Google Drive","ლოკალური → Google Drive"),
            SyncChoice.Drive=>T("Google Drive → Local","Google Drive → ლოკალური"),
            SyncChoice.Skip=>T("Skipped","გამოტოვებულია"),
            _=>T("Undecided","ასარჩევია")
        };
        Details.SuspendLayout();
        try {
            Details.Rows.Clear();
            foreach(var diff in row.Differences) {
                string field=Field(diff.Field,diff.ProductName);
                string? local=Display(diff.Field,diff.Local),drive=Display(diff.Field,diff.Drive);
                int index=Details.Rows.Add(field,local??"—",drive??"—");
                var cells=Details.Rows[index].Cells;
                cells[0].ToolTipText=diff.Article==null?field:field+Environment.NewLine+L.Sku+" • "+diff.Article;
                void Style(int col,ValueMark mark,string? value) {
                    if(value==null) return;
                    var style=cells[col].Style;
                    (style.Font,style.ForeColor,style.BackColor)=ComparisonStyle.Colors(mark,index%2==0?Luna.Paper:Luna.Wash);
                    cells[col].ToolTipText=value;
                }
                Style(1,commands.Local.Mark,local);
                Style(2,commands.Other.Mark,drive);
            }
            if(row.Differences.Count==0)
                Details.Rows.Add(T("XML formatting only","მხოლოდ XML ფორმატი"),"—","—");
            Details.ClearSelection();
        } finally { Details.ResumeLayout(true); }
    }

    static string? Display(string path,string? value)=>path!="EntityType"?value:value switch {
        "Auto"=>T("Automatic","ავტომატური"), "Individual"=>T("Private individual","ფიზიკური პირი"),
        "Company"=>T("Company","კომპანია"), "SmallBusiness"=>T("Small business","მცირე ბიზნესი"),
        "Government"=>T("Government","სახელმწიფო უწყება"), "Market"=>T("Market / shop","მარკეტი / მაღაზია"),
        "Warehouse"=>T("Warehouse","საწყობი"), "Workshop"=>T("Workshop","სახელოსნო"),
        "Factory"=>T("Factory","ქარხანა"), "Branch"=>T("Branch","ფილიალი"),
        "Group"=>T("Group","ჯგუფი"), "Transport"=>T("Transport","ტრანსპორტი"), _=>value
    };

    static string Field(string path,string? productName=null)=>string.Join(" • ",path.Split('.').Select(part=>{
        var split=part.IndexOf('[');
        var key=split<0?part:part[..split];
        if (key=="Items" && split>=0 && productName!=null) return "#"+part[(split+1)..^1]+"  "+productName;
        string title=key switch {
            "Supplier"=>L.Seller, "Client"=>L.Client, "Name"=>L.LegalName, "TradeName"=>L.Brand,
            "TaxId"=>L.VATID, "Phone"=>L.Phone, "City"=>L.City, "Address"=>L.Address,
            "Date"=>L.Date, "Number"=>L.Number, "Note"=>L.Note, "Items"=>L.ProductName,
            "Article"=>L.Sku, "Quantity"=>L.Quantity, "UnitPrice"=>L.UnitPrice, "Unit"=>L.UnitLabel,
            "Bank"=>L.Bank, "BankCode"=>L.BankCode, "Account"=>L.Account, "BankDetails"=>L.BankDetails,
            "Amount"=>L.AmountLabel, "UpdatedUtc"=>T("Modified (UTC)","შეცვლილია (UTC)"),
            "CreatedUtc"=>T("Added (UTC)","დამატებულია (UTC)"),
            "Label"=>T("Label","იარლიყი"), "Color"=>T("Color","ფერი"), "Archived"=>T("Archived","არქივში"),
            "IsTaxPayer"=>T("Taxpayer","გადასახადის გადამხდელი"), "CategoryIds"=>T("Category","კატეგორია"),
            "ParentId"=>T("Parent","მშობელი"), "Phones"=>L.Phone, "Emails"=>T("Email","ელფოსტა"),
            "Value"=>T("Value","მნიშვნელობა"), "IsPrimary"=>T("Primary","ძირითადი"), "Person"=>T("Person","პირი"),
            "Logo"=>T("Logo","ლოგო"), "Data"=>T("Embedded image","ჩაშენებული სურათი"),
            "Href"=>T("Linked image","მიბმული სურათი"), "EntityType"=>T("Entity type","სუბიექტის ტიპი"),
            "Metadata"=>T("Metadata","მეტამონაცემები"), "Key"=>T("Key","გასაღები"),
            "Links"=>T("Link","კავშირი"), "TargetId"=>T("Target","სამიზნე"),
            "Locations" or "Addresses"=>L.Address, "Contacts"=>T("Contact","კონტაქტი"),
            "Country"=>T("Country","ქვეყანა"), "Region"=>T("Region","რეგიონი"),
            "District"=>T("District","რაიონი"), "Street"=>T("Street","ქუჩა"),
            "Building"=>T("Building","შენობა"), "PostalCode"=>T("Postal code","საფოსტო კოდი"),
            "Latitude"=>T("Latitude","განედი"), "Longitude"=>T("Longitude","გრძედი"),
            _=>key
        };
        return split<0?title:title+" "+part[(split+1)..^1];
    }));
}
