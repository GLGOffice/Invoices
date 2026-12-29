using GLGOffice.Invoices.Presentation;

namespace GLGOffice.Invoices.Forms;

partial class MainForm
{
    readonly LanguageMenu language = new(Icons.Get("World"));

    internal static LanguageSession<MainForm> Session(MainForm first, string file,
        Func<MainForm> create, InvoicePresenter? presenter)
    {
        void Attach(MainForm form)
        {
            if (presenter == null) return;
            presenter.Attach(form);
            form.FormClosing += (_, e) => e.Cancel = !presenter.MayClose();
        }
        return new(first, file, create, form => form.grid.EndEdit(),
            (previous, next) => next.RestoreView(previous), Attach);
    }

    // A draft can contain an incomplete item. Copy the raw cells rather than
    // converting through the validated XML model or recomputing client prices.
    void RestoreView(MainForm old)
    {
        old.lookupRequest?.Cancel();
        loading = true;
        checking = true;
        try
        {
            appearance.SelectedIndex = old.appearance.SelectedIndex;
            date.Value = old.date.Value;
            foreach (var pair in fields) pair.Value.Text = old.fields[pair.Key].Text;
            sort.SelectedIndex = old.sort.SelectedIndex;
            foreach (DataGridViewRow row in old.grid.Rows)
            {
                int i = grid.Rows.Add();
                foreach (DataGridViewCell cell in row.Cells) grid.Rows[i].Cells[cell.ColumnIndex].Value = cell.Value;
                grid.Rows[i].Tag = row.Tag;
            }
            foreach (DataGridViewColumn col in old.grid.Columns)
                grid.Columns[col.Index].HeaderCell.SortGlyphDirection = col.HeaderCell.SortGlyphDirection;
            if (old.grid.CurrentCell is { } activeCell)
                grid.CurrentCell = grid.Rows[activeCell.RowIndex].Cells[activeCell.ColumnIndex];
            grid.ClearSelection();
            foreach (int row in old.Selection) grid.Rows[row].Selected = true;
            DirectoryPath(old.library);
            StockChanged(old.stock);
            Lock(old.protectedInvoice);
            Status(old.activeFile, old.pending, old.activeSource, old.productCount, old.pdfFolder);
            SelectionStatus();
            PlaceFields();
            int top = old.grid.FirstDisplayedScrollingRowIndex;
            if (top >= 0 && top < grid.RowCount)
                grid.FirstDisplayedScrollingRowIndex = top;
            var scroll = old.workspace.AutoScrollPosition;
            workspace.AutoScrollPosition = new Point(-scroll.X, -scroll.Y);
        }
        finally { checking = old.checking; loading = false; }
    }
}
