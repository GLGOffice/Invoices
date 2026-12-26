using GLGOffice.Invoices.Services;
using System.Drawing.Printing;
using GLGOffice.Invoices.Models;

namespace GLGOffice.Invoices.Forms;
partial class MainForm
{
    public void Print(InvoiceType b, bool preview)
    {
        using var doc = new PrintDocument
        {
            DocumentName = "Invoice-" + b.Number
        };
        int page = 0;
        doc.BeginPrint += (_, _) => page = 0;
        doc.PrintPage += (_, e) => DrawPage(e, b, page++);
        void A4()
        {
            doc.DefaultPageSettings.Landscape = false;
            doc.DefaultPageSettings.PaperSize = doc.PrinterSettings.PaperSizes.Cast<PaperSize>().FirstOrDefault(p => p.Kind == PaperKind.A4) ?? new PaperSize("A4", 827, 1169);
        }

        A4();
        if (preview)
        {
            using var dlg = new PrintPreviewDialog
            {
                Document = doc,
                Width = 960,
                Height = 880,
                StartPosition = FormStartPosition.CenterParent
            };
            dlg.ShowDialog(this);
        }
        else
        {
            using var dlg = new PrintDialog
            {
                Document = doc,
                UseEXDialog = true
            };
            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                A4();
                doc.Print();
            }
        }
    }

    public void ExportPdf(InvoiceType invoice)
    {
        using var dlg=new SaveFileDialog{Filter="PDF|*.pdf",FileName="Invoice-"+string.Concat(invoice.Number.Where(char.IsLetterOrDigit))+".pdf"};
        var config=Path.Combine(Directory.GetParent(Directory.GetParent(library)!.FullName)!.FullName,"Paths.xml");
        if(File.Exists(config)&&Documents.Load<Paths>(config).PdfRoot is string root && Directory.Exists(root))
            dlg.InitialDirectory=Directory.CreateDirectory(Path.Combine(root,invoice.Date.ToString("yyyy"))).FullName;
        if(dlg.ShowDialog(this)!=DialogResult.OK)return;
        if(!dlg.FileName.EndsWith(".pdf",StringComparison.OrdinalIgnoreCase))throw new IOException("PDF only");
        InvoicePage.Export(invoice,dlg.FileName,theme);
    }
    void DrawPage(PrintPageEventArgs e,InvoiceType bill,int page)
    {
        var g=e.Graphics!;
        g.TranslateTransform(30.56f-e.PageSettings.HardMarginX,27.78f-e.PageSettings.HardMarginY);
        g.ScaleTransform(0.678f/0.72f,0.678f/0.72f);
        using var border=new Pen(Color.Black,1.7f);
        foreach(var m in InvoicePage.Layout(bill,page,theme))
        {
            RectangleF rect=new(m.X,m.Y,m.W,m.H);
            if(m.Kind=="logo"){g.DrawImage(logo,rect);continue;}
            if(m.Kind=="frame"){g.DrawRectangle(border,rect);continue;}
            if(m.Kind!="text")
            {
                int shade=m.Kind switch{"black"=>0,"gray"=>133,"stripe"=>169,_=>222};
                using var brush=new SolidBrush(m.Kind switch{"navy"=>Color.FromArgb(22,53,82),"blue"=>Color.FromArgb(209,229,243),_=>Color.FromArgb(shade,shade,shade)});
                g.FillRectangle(brush,rect);continue;
            }
            using var format=new StringFormat{LineAlignment=StringAlignment.Center,Alignment=m.Align switch{"R"=>StringAlignment.Far,"C"=>StringAlignment.Center,_=>StringAlignment.Near}};
            rect.Inflate(-3,0);
            for(float size=(float)m.Size;;size-=0.5f)
            {
                if(size<6)throw new InvalidDataException("ტექსტი არ ეტევა: "+m.Text);
                using var font=new Font("Segoe UI",size*0.72f,m.Y==50?FontStyle.Bold|FontStyle.Italic:m.Bold?FontStyle.Bold:FontStyle.Regular);
                var measured=g.MeasureString(m.Text,font,(int)rect.Width,format);
                if(measured.Height>rect.Height||measured.Width>rect.Width+1)continue;
                g.DrawString(m.Text,font,m.White?Brushes.White:m.Y==50?Brushes.Gray:Brushes.Black,rect,format);
                break;
            }
        }
        e.HasMorePages=page+1<InvoicePage.Count(bill,theme);
    }
}
