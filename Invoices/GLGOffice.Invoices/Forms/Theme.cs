using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Services;
using GLGOffice.Invoices.Presentation;

namespace GLGOffice.Invoices.Forms;

partial class MainForm
{
    readonly Dictionary<string,Control> overlays=new();
    readonly ToolStripComboBox appearance=new(){DropDownStyle=ComboBoxStyle.DropDownList,AutoSize=false,Width=94,ToolTipText=L.InvoiceTheme};
    InvoiceTheme theme=InvoiceTheme.Classic;
    static readonly string Preference=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"GLGOffice","Invoices","theme.txt");
    // Only the editor overlay is localized. The A4 themes own all printed labels.
    static string LabelFor(Slot slot)
    {
        if(!L.English)return slot.Value??"";
        return slot.Key switch
        {
            "DateLabel"=>L.Date, "NumberLabel"=>L.Number, "Customer"=>L.Client,
            "CNameLabel"=>L.LegalName+":", "CTaxIdLabel" or "STaxIdLabel"=>L.VATID+":",
            "CCityLabel" or "SCityLabel"=>L.City+":", "CAddressLabel" or "SAddressLabel"=>L.Address+":",
            "CPhoneLabel" or "SPhoneLabel"=>L.Phone+":",
            "BankTitle"=>L.BankDetails, "BankLabel"=>L.Bank, "BankCodeLabel"=>L.BankCode,
            "AccountLabel"=>L.Account, _=>slot.Value??""
        };
    }
    void BuildPage()
    {
        string? saved=null;
        try{if(File.Exists(Preference))saved=File.ReadAllText(Preference);}catch(IOException){}
        theme=InvoiceTheme.All.FirstOrDefault(t=>t.Id==saved)??InvoiceTheme.Classic;
        foreach(var variant in InvoiceTheme.All)appearance.Items.Add(variant.Id);
        appearance.SelectedItem=theme.Id;
        date.AccessibleName=L.InvoiceDate;
        appearance.AccessibleName=L.InvoiceTheme;
        sort.AccessibleName=L.SortColumn;
        grid.AccessibleName=L.InvoiceItems;
        bar.Items.Insert(0,appearance);
        bar.Items.Insert(1,new ToolStripSeparator());
        date.ValueChanged+=(_,_)=>Touch();
        serial=new RaisedButton{Image=Icons.Get(Command.Serial),AccessibleName=L.AssignNumber};
        serial.Click+=(_,_)=>Requested(Command.Serial);
        serial.AccessibleDescription=L.SerialTip;
        hints.SetToolTip(serial,serial.AccessibleDescription);
        sheet.Controls.Add(serial);
        UpdateLookupButton();
        rs.FontChanged+=(_,_)=>PlaceFields();
        rs.Click+=async(_,_)=>await FetchTaxpayer();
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
                var hint=layout.TryGetValue(slot.Key+"Label",out var label) ? LabelFor(label).TrimEnd(':') : slot.Key switch
                {
                    "STradeName"=>L.Brand,"SName"=>L.Seller,"CTradeName"=>L.ClientBrand,"Note"=>L.Note,_=>slot.Key
                };
                var text=Field(slot.Key,hint,0,0,100,22,size,slot.Bold?FontStyle.Bold:FontStyle.Regular);
                if(slot.Key is "CTaxId" or "CCity" or "CAddress" or "CPhone")text.AccessibleName=L.ClientPrefix+hint;
                if(slot.Key is "STaxId" or "SCity" or "SAddress" or "SPhone")text.AccessibleName=L.SellerPrefix+hint;
                text.TextAlign=slot.Align=="C"?HorizontalAlignment.Center:HorizontalAlignment.Left;
                if(slot.Key=="SName"&&!Classic.Contrast)text.ForeColor=Color.DimGray;
                control=text.Parent!;
            }
            else control=Caption(LabelFor(slot),0,0,1,1,Color.White,size,slot.Align switch
                {"C"=>ContentAlignment.MiddleCenter,"R"=>ContentAlignment.MiddleRight,_=>ContentAlignment.MiddleLeft});
            if(control.Parent==null)sheet.Controls.Add(control);
            overlays.Add(slot.Key,control);
        }
        int order=0;
        foreach(var slot in layout.Values.Where(s=>s.Editable))
        {
            overlays[slot.Key].TabIndex=order++;
            if(slot.Key=="Number")serial.TabIndex=order++;
            if(slot.Key=="CTaxId")rs.TabIndex=order++;
        }
        actions.TabIndex=overlays["CPhone"].TabIndex+1;
        actions.TabStop=true;
        grid.TabIndex=actions.TabIndex+1;
        foreach(var key in new[]{"Bank","BankCode","Account","Note"})overlays[key].TabIndex=++order;
        appearance.SelectedIndexChanged+=(_,_)=>{
            if(appearance.SelectedIndex<0)return;
            theme=InvoiceTheme.All[appearance.SelectedIndex];
            if(checking){PlaceFields();return;}
            PlaceFields();
            try{Directory.CreateDirectory(Path.GetDirectoryName(Preference)!);File.WriteAllText(Preference,theme.Id);}
            catch(Exception ex){Error(ex.Message);}
        };
    }
    bool placing;
    void PlaceFields()
    {
        if(placing||grid.ColumnCount!=6||IsDisposed||Disposing||sheet.IsDisposed)return;
        placing=true;
        sheet.SuspendLayout();
        try
        {
            int Px(double v)=>(int)Math.Round(v*DeviceDpi/96d);
            int Paper(double v)=>Px(v*880/812);
            int Y(double v)=>Px(14)+Paper(v);
            // Narrow windows may lose the paper margins. Keep the logo, captions and controls at reading size.
            sheet.Width=Math.Clamp(workspace.Width-SystemInformation.VerticalScrollBarWidth-Px(20),Px(660),Px(930));
            int inset=Math.Clamp((sheet.ClientSize.Width-Px(880))/2,Px(8),Px(24));
            int width=sheet.ClientSize.Width-2*inset,right=inset+width;
            int X(double v)=>inset+(int)Math.Round(v*width/812);
            int headingLeft=Math.Max(inset+Paper(386),right-Paper(219));
            int labelWidth=Paper(110);
            int clientStart=X(theme.SideBySide?412:0)+labelWidth;
            int labelSize(string text)=>TextRenderer.MeasureText(text,rs.Font).Width;
            int lookupWidth=Math.Max(labelSize(LookupLabel),labelSize(CancelLookupLabel))+Px(36);
            int lookupHeight=Math.Max(Px(30),rs.Font.Height+Px(12));
            int minId=Math.Max(Px(104),TextRenderer.MeasureText("00000000000",fields["CTaxId"].Font).Width+Px(6));
            int gap=Px(6);
            bool stack=right-clientStart<minId+gap+lookupWidth;
            int idWidth=stack?right-clientStart:Math.Min(Px(166),right-clientStart-gap-lookupWidth);
            int extra=stack?lookupHeight+gap:Math.Max(0,lookupHeight+Px(4)-Paper(20));
            int actionHeight=Px(33);
            actions.SetBounds(inset,Y(theme.TableY)+extra-actionHeight,width,actionHeight);
            grid.SetBounds(inset,actions.Bottom,width,grid.ColumnHeadersHeight+Px(3)+Math.Clamp(grid.RowCount,1,6)*grid.RowTemplate.Height);
            for(int i=0;i<6;i++)grid.Columns[i].FillWeight=theme.Columns[i+1]-theme.Columns[i];
            sum.SetBounds(inset,grid.Bottom,width,Px(26));
            var ink=Classic.Contrast?SystemColors.ControlText:theme.Accent=="navy"?Color.FromArgb(22,53,82):Color.Black;
            grid.ColumnHeadersDefaultCellStyle.BackColor=grid.ColumnHeadersDefaultCellStyle.SelectionBackColor=sum.BackColor=ink;
            if(Classic.Contrast)grid.ColumnHeadersDefaultCellStyle.ForeColor=grid.ColumnHeadersDefaultCellStyle.SelectionForeColor=sum.ForeColor=SystemColors.Control;
            int bankY=theme.TableY+Math.Max(1,(int)Math.Ceiling((sum.Bottom-actions.Bottom)*96d/DeviceDpi*812/880))+theme.FooterGap-22;
            // Use a little of the existing white space above the bank block for the taller lookup.
            if(theme.SideBySide)bankY-=Math.Min(12,(int)Math.Round(extra*96d/DeviceDpi*812/880));
            foreach(var slot in theme.Fields(new InvoiceType(),bankY))
            {
                var control=overlays[slot.Key];
                int x=X(slot.X),end=X(slot.X+slot.W),y=Y(slot.Y),h=Y(slot.Y+slot.H)-y;
                switch(slot.Key)
                {
                    case "STradeName" or "Rule" or "SName" or "Logo":
                        x=inset+Paper(slot.X);end=inset+Paper(slot.X+slot.W);break;
                    case "Heading":x=headingLeft;break;
                    case "DateLabel" or "NumberLabel":x=headingLeft;end=right-Paper(108);break;
                    case "Date" or "Number":x=right-Paper(108);break;
                    case "Customer" or "CTradeName" or "Note" or "BankTitle":break;
                    default:
                        if(slot.Key.EndsWith("Label",StringComparison.Ordinal))end=x+labelWidth;
                        else x=X(slot.X-110)+labelWidth;
                        if(!theme.SideBySide&&slot.Key.StartsWith('S'))end=Math.Min(end,headingLeft-Px(6));
                        break;
                }
                if(slot.Y>=bankY||slot.Key is "CCityLabel" or "CCity" or "CAddressLabel" or "CAddress" or "CPhoneLabel" or "CPhone")y+=extra;
                if(slot.Key is "CTaxId" or "CTaxIdLabel")
                {
                    if(slot.Key=="CTaxId")
                    {
                        end=x+idWidth;
                        int start=stack?Math.Min(x,right-lookupWidth):end+gap;
                        rs.SetBounds(start,stack?y+h+gap/2:y+(h+extra-lookupHeight)/2,lookupWidth,lookupHeight);
                    }
                    if(!stack)y+=extra/2;
                }
                if(slot.Key=="Number")
                {
                    end=right-Px(34);
                    serial.SetBounds(right-Px(31),y+Px(1),Px(31),h-Px(2));
                }
                control.SetBounds(x,y,end-x,h);
                if(control==date)control.Top=y+Math.Max(0,(h-control.Height)/2);
                if(slot.Editable&&control is Panel frame&&fields[slot.Key] is TextBox field)
                    frame.Padding=new Padding(Px(3),field.Multiline?Px(2):Math.Max(0,(h-field.Font.Height-Px(1))/2),Px(2),Px(1));
                if(!slot.Editable)control.BackColor=slot.Fill switch
                {
                    "black" or "navy"=>ink,
                    _ when Classic.Contrast=>SystemColors.Window,
                    "gray"=>Color.Gray,"blue"=>Color.FromArgb(209,229,243),"light"=>Color.Gainsboro,_=>Color.White
                };
                if(control is Label label)
                {
                    label.BorderStyle=slot.Border?BorderStyle.FixedSingle:BorderStyle.None;
                    if(Classic.Contrast)label.ForeColor=SystemColors.WindowText;
                }
            }
            sheet.Height=overlays.Values.Max(c=>c.Bottom)+Px(18);
            pageArea.Height=sheet.Height+Px(20);
            CenterSheet();
        }
        finally{sheet.ResumeLayout();placing=false;}
    }
}
