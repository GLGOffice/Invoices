using GLGOffice.Invoices.Models;
using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using System.Globalization;

namespace GLGOffice.Invoices.Services;

public record Mark(int X,int Y,int W,int H,string Kind,string Text="",double Size=12,string Align="L",bool Bold=false,bool White=false);
public static class InvoicePage
{
    public static int Count(InvoiceType bill,InvoiceTheme? theme=null)
    {
        int rows=(theme??InvoiceTheme.Classic).RowsPerPage;
        return (bill.Items.Count+rows-1)/rows;
    }
    static string Money(decimal n)=>n.ToString("N2",CultureInfo.InvariantCulture)+" ₾";
    public static List<Mark> Layout(InvoiceType bill,int page,InvoiceTheme? selected=null)
    {
        List<Mark> marks=[];
        void Box(int x,int y,int w,int h,string color)=>marks.Add(new(x,y,w,h,color));
        void T(int x,int y,int w,int h,string? text,double size=12,string align="L",bool bold=false,bool white=false)
        {
            if(!string.IsNullOrEmpty(text))marks.Add(new(x,y,w,h,"text",text,size,align,bold,white));
        }
        var theme=selected??InvoiceTheme.Classic;
        int Capacity=theme.RowsPerPage;
        int[] edges=theme.Columns;
        string[] titles=["არტიკული","დასახელება","ზომის\nერთეული","რაოდენობა","ერთეულის\nფასი","თანხა"];
        void Row(int y,int h,string[] values,string fill,bool head=false,bool total=false)
        {
            for(int i=0;i<6;i++)
            {
                int end=total&&i==3?5:i+1;
                int w=edges[end]-edges[i]-1;
                Box(edges[i],y,w,h-1,fill);
                T(edges[i],y,w,h-1,values[i],12,head||i<3?"C":"R",true,head||total);
                i=end-1;
            }
        }
        Row(theme.TableY,46,titles,theme.Accent,true);
        int pos=theme.TableY+46;
        foreach(var item in bill.Items.Skip(page*Capacity).Take(Capacity))
        {
            Row(pos,22,[item.Article??"",item.Name,item.Unit??"",item.Quantity.ToString("0.00##########################",CultureInfo.InvariantCulture),Money(item.UnitPrice),InvoiceAmounts.Line(item.Quantity*item.UnitPrice)+" ₾"],pos%44==42?"stripe":"light");
            pos+=22;
        }
        if(page==Count(bill,theme)-1)
        {
            Row(pos,22,["","","","ჯამური თანხა დღგ-ს ჩათვლით","",Money(InvoiceAmounts.Total(bill))],theme.Accent,total:true);
        }
        int bankY=pos+theme.FooterGap;
        foreach(var slot in theme.Fields(bill,bankY))
        {
            if(slot.Y>=bankY && page!=Count(bill,theme)-1)continue;
            if(slot.Fill!="")Box(slot.X,slot.Y,slot.W,slot.H,slot.Fill);
            if(slot.Border)Box(slot.X,slot.Y,slot.W,slot.H,"frame");
            T(slot.X,slot.Y,slot.W,slot.H,slot.Value??"",slot.Size,slot.Align,slot.Bold);
        }
        if(Count(bill,theme)>1)T(660,1112,152,20,$"{page+1} / {Count(bill,theme)}",11,"R");
        return marks;
    }
    sealed class Fonts:IFontResolver
    {
        public byte[] GetFont(string face)
        {
            using var s=Documents.Asset("Assets."+face+".ttf");
            using var memory=new MemoryStream();s.CopyTo(memory);return memory.ToArray();
        }
        public FontResolverInfo ResolveTypeface(string family,bool bold,bool italic)=>new(family=="GEL"?"NotoSans-Bold":italic?"DejaVuSans-BoldOblique":bold?"DejaVuSans-Bold":"DejaVuSans");
    }
    public static void Export(InvoiceType bill,string file,InvoiceTheme? theme=null)
    {
        Documents.Check(bill);
        GlobalFontSettings.FontResolver??=new Fonts();
        using var doc=new PdfDocument();
        using var stream=Documents.Asset("Assets.Logo.png");
        using var logo=XImage.FromStream(stream);
        for(int p=0;p<Count(bill,theme);p++)
        {
            var page=doc.AddPage();page.Size=PdfSharp.PageSize.A4;
            using var g=XGraphics.FromPdfPage(page);
            g.TranslateTransform(22,20);g.ScaleTransform(0.678);
            foreach(var m in Layout(bill,p,theme))
            {
                var rect=new XRect(m.X,m.Y,m.W,m.H);
                if(m.Kind=="logo"){g.DrawImage(logo,rect);continue;}
                if(m.Kind=="frame"){g.DrawRectangle(new XPen(XColors.Black,1.7),rect);continue;}
                if(m.Kind!="text")
                {
                    int shade=m.Kind switch{"black"=>0,"gray"=>133,"stripe"=>169,_=>222};
                    g.DrawRectangle(new XSolidBrush(m.Kind switch{"navy"=>XColor.FromArgb(22,53,82),"blue"=>XColor.FromArgb(209,229,243),_=>XColor.FromArgb(shade,shade,shade)}),rect);continue;
                }
                bool subtitle=m.Y==50;
                var lines=m.Text.Replace("\r","").Split('\n');
                for(double size=m.Size;;size-=0.5)
                {
                    if(size<6)throw new InvalidDataException("ტექსტი არ ეტევა: "+m.Text);
                    var font=new XFont(m.Text.EndsWith("₾")?"GEL":"Invoice",size,subtitle?XFontStyleEx.BoldItalic:m.Bold?XFontStyleEx.Bold:XFontStyleEx.Regular);
                    var output=new List<string>();
                    foreach(var line in lines)
                    {
                        string part="";
                        foreach(var word in line.Split(' '))
                        {
                            var candidate=part.Length==0?word:part+" "+word;
                            if(m.H>=46 && part!="" && g.MeasureString(candidate,font).Width>m.W-6){output.Add(part);part=word;}
                            else part=candidate;
                        }
                        output.Add(part);
                    }
                    double step=size*1.18;
                    if(output.Count*step>m.H||output.Any(l=>g.MeasureString(l,font).Width>m.W-6))continue;
                    double y=m.Y+(m.H-output.Count*step)/2;
                    foreach(var line in output)
                    {
                        var format=m.Align switch{"C"=>XStringFormats.Center,"R"=>XStringFormats.CenterRight,_=>XStringFormats.CenterLeft};
                        g.DrawString(line,font,m.White?XBrushes.White:subtitle?XBrushes.Gray:XBrushes.Black,new XRect(m.X+3,y,m.W-6,step),format);
                        y+=step;
                    }
                    break;
                }
            }
        }
        var tmp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{doc.Save(tmp);File.Move(tmp,file,true);}finally{File.Delete(tmp);}
    }
}
