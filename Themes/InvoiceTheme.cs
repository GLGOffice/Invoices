using GLGOffice.Invoices.Models;

namespace GLGOffice.Invoices.Services;

// Coordinates are in 812-unit paper space. Keys are independent of translated captions.
public record Slot(string Key,int X,int Y,int W,int H,string? Value,double Size=12,
    string Align="L",bool Bold=false,string Fill="",bool Border=false,bool Editable=false);
public record InvoiceTheme(string Id,int TableY,int RowsPerPage,int FooterGap,int BankX,
    int[] Columns,bool SideBySide, string Accent)
{
    public static readonly InvoiceTheme Classic=new("2019",392,17,99,0,[0,110,378,474,594,704,812],false,"black");
    public static readonly InvoiceTheme Compact=new("Compact",278,23,62,434,[0,100,397,485,586,698,812],true,"navy");
    public static IReadOnlyList<InvoiceTheme> All {get;}=[Classic,Compact];
    public IEnumerable<Slot> Fields(InvoiceType bill,int bankY)
    {
        var s=bill.Supplier;
        yield return new("STradeName",6,0,288,42,s.TradeName,36,"L",true,Editable:true);
        yield return new("Rule",7,41,292,5,"",Fill:Accent);
        yield return new("SName",6,50,288,32,s.Name,20,"L",true,Editable:true);
        yield return new("Logo",297,0,82,82,"",Fill:"logo");
        yield return new("Heading",593,0,219,48,"INVOICE",32,"C",true,SideBySide?"blue":"gray");
        yield return new("DateLabel",593,48,111,29,"თარიღი",15,"C",true,Border:true);
        yield return new("Date",704,48,108,29,bill.Date.ToString("dd.MM.yyyy"),15,"C",true,Border:true,Editable:true);
        yield return new("NumberLabel",593,77,111,29,"ნომერი",15,"C",true,Border:true);
        yield return new("Number",704,77,108,29,bill.Number,15,"C",true,Border:true,Editable:true);
        string[] labels=["სახელწოდება","ს/კ","ქალაქი","მისამართი","ტელეფონი"];
        string[] ids=["Name","TaxId","City","Address","Phone"];
        int left=SideBySide?412:0, top=SideBySide?146:251;
        yield return new("Customer",left,top-25,SideBySide?128:378,24,"კლიენტი",14,"C",true,SideBySide?"blue":"");
        yield return new("CTradeName",SideBySide?541:380,top-25,SideBySide?271:432,24,bill.Client.TradeName,13,Editable:true);
        foreach(bool client in new[]{false,true})
        {
            int x=client?left:0;
            var p=client?bill.Client:s;
            string?[] values=[p.Name,p.TaxId,p.City,p.Address,p.Phone];
            for(int i=client?0:1;i<5;i++)
            {
                int y=(client?top:SideBySide?105:87)+i*20;
                string key=(client?"C":"S")+ids[i];
                yield return new(key+"Label",x,y,110,20,labels[i]+":",12,"R",true);
                yield return new(key,x+110,y,SideBySide?290:client?702:475,20,values[i],Editable:true);
            }
        }
        yield return new("BankTitle",BankX,bankY,378,32,"საბანკო რეკვიზიტები",20,"L",true,SideBySide?"blue":"gray",true);
        string[] bankKeys=["Bank","BankCode","Account"], captions=["ბანკი","საბანკო კოდი","ანგარიში"];
        string[] bank=[bill.BankDetails.Bank,bill.BankDetails.BankCode,bill.BankDetails.Account];
        for(int i=0;i<3;i++)
        {
            int y=bankY+32+21*i;
            yield return new(bankKeys[i]+"Label",BankX,y,110,21,captions[i],12,"C",true,"light",true);
            yield return new(bankKeys[i],BankX+110,y,268,21,bank[i],12,"C",true,Border:true,Editable:true);
        }
        yield return new("Note",0,SideBySide?bankY:bankY+98,SideBySide?414:812,SideBySide?95:46,bill.Note,13,Editable:true);
    }
}
