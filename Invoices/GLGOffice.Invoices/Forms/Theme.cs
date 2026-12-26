using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Services;
using GLGOffice.Invoices.Presentation;

namespace GLGOffice.Invoices.Forms;

partial class MainForm
{
    readonly Dictionary<string,Control> overlays=new();
    readonly ToolStripComboBox appearance=new(){DropDownStyle=ComboBoxStyle.DropDownList,AutoSize=false,Width=94,ToolTipText="ინვოისის თემა"};
    InvoiceTheme theme=InvoiceTheme.Classic;
    static readonly string Preference=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GLGOffice","Invoices","theme.txt");
    void BuildPage()
    {
        string? saved=null;
        try{if(File.Exists(Preference))saved=File.ReadAllText(Preference);}catch(IOException){}
        theme=InvoiceTheme.All.FirstOrDefault(t=>t.Id==saved)??InvoiceTheme.Classic;
        foreach(var variant in InvoiceTheme.All)appearance.Items.Add(variant.Id);
        appearance.SelectedItem=theme.Id;
        date.AccessibleName="ინვოისის თარიღი";
        appearance.AccessibleName="ინვოისის თემა";
        sort.AccessibleName="დალაგების სვეტი";
        grid.AccessibleName="ინვოისის პროდუქცია";
        bar.Items.Insert(0,appearance);
        clientPicker.AutoSize=true;
        clientPicker.Click+=(_,_)=>Requested(Command.Clients);
        date.ValueChanged+=(_,_)=>Touch();
        serial=new Button{Image=Icons.Get(Command.Serial),AccessibleName="ნომრის მინიჭება"};
        serial.Click+=(_,_)=>Requested(Command.Serial);
        hints.SetToolTip(serial,"ნომრის მინიჭება წლის PDF ფაილების მიხედვით");
        sheet.Controls.Add(serial);
        rs.Click+=FetchName;
        hints.SetToolTip(rs,"RS.ge • სახელის მოძიება ს/კ-ით / გაუქმება");
        sheet.Controls.Add(rs);
        var layout=theme.Fields(new InvoiceType(),600).ToDictionary(x=>x.Key);
        foreach(var slot in layout.Values)
        {
            Control control;
            float size=(float)Math.Clamp(slot.Size*0.70,8.5,22);
            if(slot.Key=="Logo")control=new PictureBox{Image=logo,SizeMode=PictureBoxSizeMode.StretchImage};
            else if(slot.Key=="Rule")control=new Panel();
            else if(slot.Key=="Date")control=date;
            else if(slot.Editable)
            {
                var hint=layout.GetValueOrDefault(slot.Key+"Label")?.Value?.TrimEnd(':')??slot.Key switch
                {
                    "STradeName"=>"ბრენდი","SName"=>"გამყიდველი","CTradeName"=>"კლიენტის ბრენდი","Note"=>"შენიშვნა",_=>slot.Key
                };
                var text=Field(slot.Key,hint,0,0,100,22,size,slot.Bold?FontStyle.Bold:FontStyle.Regular);
                if(slot.Key is "CTaxId" or "CCity" or "CAddress" or "CPhone")text.AccessibleName="კლიენტი • "+hint;
                if(slot.Key is "STaxId" or "SCity" or "SAddress" or "SPhone")text.AccessibleName="გამყიდველი • "+hint;
                text.TextAlign=slot.Align=="C"?HorizontalAlignment.Center:HorizontalAlignment.Left;
                if(slot.Key=="SName")text.ForeColor=Color.DimGray;
                control=text.Parent!;
            }
            else control=Caption(slot.Value??"",0,0,1,1,Color.White,size,slot.Align switch
                {"C"=>ContentAlignment.MiddleCenter,"R"=>ContentAlignment.MiddleRight,_=>ContentAlignment.MiddleLeft});
            if(control.Parent==null)sheet.Controls.Add(control);
            overlays.Add(slot.Key,control);
        }
        appearance.SelectedIndexChanged+=(_,_)=>{
            if(appearance.SelectedIndex<0)return;
            theme=InvoiceTheme.All[appearance.SelectedIndex];
            if(checking){PlaceFields();return;}
            PlaceFields();
            try{Directory.CreateDirectory(Path.GetDirectoryName(Preference)!);File.WriteAllText(Preference,theme.Id);}
            catch(Exception ex){Error(ex.Message);}
        };
    }
    void PlaceFields()
    {
        if(grid.ColumnCount!=6||IsDisposed||Disposing||sheet.IsDisposed)return;
        sheet.SuspendLayout();
        try
        {
            int Px(double v)=>(int)Math.Round(v*DeviceDpi/96d);
            int X(double v)=>Px(24+v*880/812);
            int Y(double v)=>Px(14+v*880/812);
            int top=Y(theme.TableY)-Px(32);
            actions.SetBounds(X(0),top,Px(880),Px(32));
            grid.SetBounds(X(0),actions.Bottom,Px(880),grid.ColumnHeadersHeight+Px(3)+Math.Clamp(grid.RowCount,1,6)*grid.RowTemplate.Height);
            for(int i=0;i<6;i++)grid.Columns[i].FillWeight=theme.Columns[i+1]-theme.Columns[i];
            sum.SetBounds(X(0),grid.Bottom,Px(880),Px(26));
            var ink=theme.Accent=="navy"?Color.FromArgb(22,53,82):Color.Black;
            grid.ColumnHeadersDefaultCellStyle.BackColor=grid.ColumnHeadersDefaultCellStyle.SelectionBackColor=sum.BackColor=ink;
            int bankY=theme.TableY+Math.Max(1,(int)Math.Ceiling((sum.Bottom-actions.Bottom)*96d/DeviceDpi*812/880))+theme.FooterGap-22;
            foreach(var slot in theme.Fields(new InvoiceType(),bankY))
            {
                var control=overlays[slot.Key];
                int width=X(slot.X+slot.W)-X(slot.X);
                if(slot.Key=="CTaxId")width-=Px(58);
                if(slot.Key=="Number")width-=Px(28);
                control.SetBounds(X(slot.X),Y(slot.Y),width,Y(slot.Y+slot.H)-Y(slot.Y));
                if(!slot.Editable)control.BackColor=slot.Fill switch
                {
                    "black" or "navy"=>ink,"gray"=>Color.Gray,"blue"=>Color.FromArgb(209,229,243),"light"=>Color.Gainsboro,_=>Color.White
                };
                if(control is Label label)label.BorderStyle=slot.Border?BorderStyle.FixedSingle:BorderStyle.None;
                if(slot.Key=="CTaxId")rs.SetBounds(control.Right,control.Top,Px(58),control.Height);
                if(slot.Key=="Number")serial.SetBounds(control.Right,control.Top,Px(28),control.Height);
            }
            sheet.Height=overlays.Values.Max(c=>c.Bottom)+Px(18);
        }
        finally{sheet.ResumeLayout();}
    }
}
