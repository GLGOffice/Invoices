using GLGOffice.Invoices.Services;
using GLGOffice.Invoices.Pricing;

namespace GLGOffice.Invoices.Forms;

partial class MainForm
{
    void VerifySyncConflicts()
    {
        var local=Sample(0);
        var cloud=Sample(0);
        cloud.Items[0].Quantity=5;
        cloud.Items[2].UnitPrice=8.25m;
        local.Note=L.English?"Collect at warehouse":"გატანა საწყობიდან";
        cloud.Note=L.English?"Delivery on Friday":"მიწოდება პარასკევს";
        var second=Sample(1);
        second.Items[1].Quantity=6;
        var time=new DateTime(2026,12,28,10,15,0,DateTimeKind.Utc);
        var id=Guid.NewGuid();
        SyncConflict[] sample=[
            SyncConflict.Invoice("Invoice-26027.xml",local,cloud),
            SyncConflict.Invoice("Invoice-26026.xml",Sample(1),second),
            SyncConflict.ClientRecord(new(){Id=id,TaxId="000000021",Name="Demo Supply",City="თბილისი",UpdatedUtc=time},
                new(){Id=id,TaxId="000000021",Name="Demo Supply",City="ბათუმი",UpdatedUtc=time.AddHours(1)}),
            SyncConflict.CategoryRecord(new(){Id=id,Label="Wholesale",Color="34,86,159",UpdatedUtc=time},
                new(){Id=id,Label="Export",Color="51,125,45",UpdatedUtc=time.AddDays(1)}),
            SyncConflict.Price("Demo Supply",new LastPrice{ClientId=id,ProductKey="sku:212020",Amount=3.25m,UpdatedUtc=time},
                new LastPrice{ClientId=id,ProductKey="sku:212020",Amount=3.80m,UpdatedUtc=time.AddMinutes(15)})
        ];
        const SyncChoice left=SyncChoice.Local,skip=SyncChoice.Skip,right=SyncChoice.Drive;
        string? asked=null;
        using(var dialog=new SyncConflictDialog("GLGOffice  •  2026",sample,message=>{asked=message;return false;})){
            dialog.Show(this);Application.DoEvents();
            var rows=dialog.Rows;
            if(dialog.Apply.Enabled||rows.Count!=5||dialog.Details.RowCount!=3||
                !dialog.Details.Rows[0].Cells[0].Value!.ToString()!.Contains(local.Items[0].Name)||
                rows.Any(r=>r.Commands.Count!=3||r.Commands.Values.Any(b=>!b.Visible||!b.Enabled||b.Image==null)))
                throw new InvalidOperationException("Invalid sync review");
            string remoteLabel=L.English?"Remote":"დისტანციური";
            var bulk=dialog.Bulk[right];
            if(dialog.Text.Contains("Drive")||dialog.Details.Columns[2].HeaderText!=remoteLabel||
                bulk.Text!=(L.English?"Use remote":remoteLabel)||
                dialog.Bulk.Values.Any(b=>b.AccessibleDescription?.Contains("Drive")==true)||
                rows.Any(r=>r.Other.AccessibleName?.Contains("Drive")==true||
                    r.Commands.Values.Any(b=>b.AccessibleDescription?.Contains("Drive")==true)))
                throw new InvalidOperationException("Conflict review must be provider independent");
            CaptureWindow(dialog,"ConflictsInitial");
            dialog.Bulk[right].PerformClick();
            if(rows.Any(r=>!r.Undo.Visible||!r.Local.Font.Strikeout||!r.Other.Font.Bold))
                throw new InvalidOperationException("Bulk download preview");
            dialog.Bulk[skip].PerformClick();
            if(rows.Any(r=>r.Local.Mark!=ValueMark.Skipped||r.Other.Font.Strikeout))
                throw new InvalidOperationException("Skip resets overwrite marks");
            foreach(var row in rows) row.Undo.PerformClick();
            if(dialog.Apply.Enabled||!rows[^1].Commands[skip].Focused) throw new InvalidOperationException("Undo sync choices");
            rows[1].Commands[right].PerformClick();
            rows[2].Commands[skip].PerformClick();
            rows[4].Commands[right].PerformClick();
            rows[0].Commands[left].PerformClick();
            if(!rows[0].Undo.Focused||!rows[0].Local.Font.Bold||!rows[0].Other.Font.Strikeout||
                !rows[1].Other.Font.Bold||rows[3].Undo.Visible||dialog.Details.RowCount!=3||
                dialog.Details.Rows[0].Cells[1].Style.Font?.Bold!=true||!dialog.Details.ReadOnly)
                throw new InvalidOperationException("Mixed sync choices or detail selection");
            dialog.CheckFit();
            if(dialog.Details.DisplayedRowCount(false)!=dialog.Details.RowCount)
                throw new InvalidOperationException("Example invoice differences should fit at the default size");
            CaptureWindow(dialog,"Conflicts");
            dialog.Apply.PerformClick();
            if(asked==null||asked.Contains("Drive")||!asked.Contains(L.English?"Remote copies":"დისტანციური ასლები")||
                dialog.DialogResult!=DialogResult.None||dialog.Choices.Count!=4)
                throw new InvalidOperationException("Declined sync review lost pending choices");
            dialog.Size=dialog.MinimumSize;
            Application.DoEvents();
            dialog.Next.PerformClick();
            rows[^1].Undo.Focus();
            dialog.CheckFit();
            CaptureWindow(dialog,"ConflictsSmall");
            dialog.CancelButton!.PerformClick();
            if(dialog.DialogResult!=DialogResult.Cancel)throw new InvalidOperationException("Cancel sync review");
            dialog.Close();
        }
        using(var many=new SyncConflictDialog("GLGOffice",sample.Concat(new[]{
                SyncConflict.Invoice("Invoice-26025.xml",Sample(2),cloud),
                SyncConflict.Invoice("Invoice-26024.xml",Sample(3),local)}).ToArray(),_=>true)) {
            many.Show(this);Application.DoEvents();
            many.Bulk[left].PerformClick();
            many.Next.PerformClick();Application.DoEvents();
            if(many.Rows.Count!=1||!many.Rows[0].Undo.Visible||many.Choices.Count!=7)
                throw new InvalidOperationException("Bulk choice lost across pages");
            many.Rows[0].Undo.PerformClick();
            many.Rows[0].Commands[right].PerformClick();
            many.Previous.PerformClick();Application.DoEvents();
            if(many.Rows.Count!=6||many.Choices.Values.Count(c=>c==right)!=1)
                throw new InvalidOperationException("Cross-page override");
            many.Size=many.MinimumSize;Application.DoEvents();
            CheckButtons(many);
            many.Apply.PerformClick();
            if(many.DialogResult!=DialogResult.OK)throw new InvalidOperationException("Confirm sync review");
            many.Close();
        }
    }
}


internal sealed partial class SyncConflictDialog
{
    internal void CheckFit()
    {
        foreach (var label in new[]{count,instructions,pageLabel,decision}) {
            if (!label.Visible) continue;
            var size=TextRenderer.MeasureText(label.Text,label.Font,Size.Empty,
                TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
            if (size.Width>label.Width||size.Height>label.Height)
                throw new InvalidOperationException($"Clipped sync label {label.Text} needs {size} in {label.Size}");
        }
        if (viewport.VerticalScroll.Visible||viewport.HorizontalScroll.Visible||
            !viewport.ClientRectangle.Contains(viewport.Controls[0].Bounds))
            throw new InvalidOperationException($"Clipped page {viewport.Controls[0].Bounds} in {viewport.ClientRectangle}");
    }
}
