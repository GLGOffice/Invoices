using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Presentation;
using GLGOffice.Invoices.Services;
using System.Globalization;

namespace GLGOffice.Invoices.Forms;
partial class MainForm
{
    static string Money(decimal n) => n.ToString("N2") + " ₾";
    void BuildGrid()
    {
        grid.SetBounds(24, 380, 880, 162);
        grid.AllowUserToAddRows = grid.AllowUserToDeleteRows = grid.AllowUserToResizeRows = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 39;
        grid.RowTemplate.Height = 25;
        grid.RowHeadersWidth = 38;
        grid.BackgroundColor = Color.White;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.MultiSelect = true;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Ink,
            ForeColor = Color.White,
            SelectionBackColor = Ink,
            Alignment = DataGridViewContentAlignment.MiddleCenter,
            WrapMode = DataGridViewTriState.True,
            Font = new Font(Font, FontStyle.Bold)
        };
        grid.RowsDefaultCellStyle.BackColor=Color.FromArgb(215,215,215);
        grid.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(240,240,240);
        grid.CellParsing+=(_,e)=>{
            if(e.ColumnIndex==4 && e.Value is string raw && raw.EndsWith(" ₾"))
            {
                e.Value=raw[..^2];
                e.ParsingApplied=true;
            }
        };
        grid.EditingControlShowing+=(_,e)=>{
            if(grid.CurrentCell?.ColumnIndex is 3 or 4 && e.Control is TextBox t)
                t.Text=Value(grid.CurrentRow!,grid.CurrentCell.ColumnIndex);
        };
        grid.CellFormatting+=(_,e)=>{if((e.ColumnIndex is 3 or 4) && decimal.TryParse(Convert.ToString(e.Value)?.Replace(',','.'),NumberStyles.AllowDecimalPoint|NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out var n) && (e.ColumnIndex!=4||decimal.Round(n,2)==n)){e.Value=e.ColumnIndex==4?n.ToString("0.00")+" ₾":n.ToString("0.00##########################");e.FormattingApplied=true;}};
        grid.DefaultCellStyle.SelectionBackColor = Color.FromArgb(197, 222, 249);
        grid.DefaultCellStyle.SelectionForeColor = Color.Black;
        grid.GridColor = Color.Gainsboro;
        for (int i = 0; i < 6; i++)
        {
            var col = new DataGridViewTextBoxColumn
            {
                HeaderText = Headers[i],
                ReadOnly = i == 5,
                SortMode = DataGridViewColumnSortMode.Programmatic,
                FillWeight = new float[]
                {
                    14,
                    31,
                    13,
                    14,
                    14,
                    14
                }[i]
            };
            if (i >= 3)
                col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            grid.Columns.Add(col);
        }

        grid.ColumnHeaderMouseClick += (_, e) =>
        {
            if (e.ColumnIndex < 0)
                return;
            sort.SelectedIndex = e.ColumnIndex;
            var h = grid.Columns[e.ColumnIndex].HeaderCell;
            Requested(h.SortGlyphDirection == SortOrder.Ascending ? Command.Desc : Command.Asc);
        };
        grid.CellValueChanged += (_, e) =>
        {
            if (loading || e.RowIndex < 0 || e.ColumnIndex == 5)
                return;
            var r = grid.Rows[e.RowIndex];
            if (e.ColumnIndex == 0)
            {
                string code = Value(r, 0);
                if (lookup(code)is Product p)
                {
                    r.Cells[1].Value = p.Name;
                    r.Cells[2].Value = p.Unit;
                    r.Cells[4].Value = p.Price;
                }
                else if (stock.Shared(code) || r.Tag is string old && old != code && stock.Matches(old).Length>0)
                    foreach (int i in new[]
                    {
                        1,
                        2,
                        4
                    }

                    )
                        r.Cells[i].Value = null;
                r.Tag = code;
            }

            Touch();
            Calculate();
        };
        grid.CurrentCellDirtyStateChanged += (_, _) =>
        {
            if (grid.IsCurrentCellDirty)
                Touch();
        };
        grid.SelectionChanged += (_, _) =>
        {
            if (!loading)
                SelectionStatus();
        };
        sheet.Controls.Add(grid);
        sum.SetBounds(24, 542, 880, 26);
        grid.RowsAdded+=(_,_)=>PlaceFields();
        grid.RowsRemoved+=(_,_)=>PlaceFields();
        Shown+=(_,_)=>PlaceFields();
        DpiChanged+=(_,_)=>BeginInvoke(PlaceFields);
        sum.BackColor = Ink;
        sum.ForeColor = Color.White;
        sum.TextAlign = ContentAlignment.MiddleRight;
        sum.Font = new Font(Font, FontStyle.Bold);
        sum.Padding = new Padding(0, 0, 12, 0);
        sheet.Controls.Add(sum);
        var menu = new ContextMenuStrip();
        foreach (var command in new[]
        {
            Command.Add,
            Command.Pick,
            Command.DuplicateRows,
            Command.Top,
            Command.Up,
            Command.Down,
            Command.Bottom,
            Command.Delete
        }

        )
            menu.Items.Add(buttons[command].Text, Icons.Get(command), (_, _) => Requested(command));
        grid.ContextMenuStrip = menu;
        grid.CellMouseDown += (_, e) =>
        {
            if (e.Button == MouseButtons.Right && e.RowIndex >= 0 && !grid.Rows[e.RowIndex].Selected)
                grid.CurrentCell = grid.Rows[e.RowIndex].Cells[Math.Max(e.ColumnIndex, 0)];
        };
    }

    void SelectionStatus()
    {
        var s = Selection;
        rowStatus.Text = $"მონიშნული {s.Length} / {grid.RowCount}";
        foreach (var c in new[]
        {
            Command.DuplicateRows,
            Command.Top,
            Command.Up,
            Command.Down,
            Command.Bottom,
            Command.Delete
        }

        )
            buttons[c].Enabled = s.Length > 0;
    }

    public void MarkSort(bool ascending) => grid.Columns[SortColumn].HeaderCell.SortGlyphDirection = ascending ? SortOrder.Ascending : SortOrder.Descending;
    public void RemoveRows(int[] indices)
    {
        grid.CancelEdit();
        foreach (var i in indices.OrderDescending())
            grid.Rows.RemoveAt(i);
        SelectionStatus();
        Calculate();
    }

    public void Rows(List<ItemType> items, int[] selection, bool edit = false)
    {
        loading = true;
        try
        {
            grid.Rows.Clear();
            foreach (var item in items)
            {
                int i = grid.Rows.Add(item.Article ?? "", item.Name, item.Unit ?? "", item.Quantity, item.UnitPrice);
                grid.Rows[i].Tag = item.Article;
            }

            if (selection.Length != 0)
                grid.CurrentCell = grid.Rows[selection[0]].Cells[0];
            grid.ClearSelection();
            foreach (int index in selection)
                grid.Rows[index].Selected = true;
            foreach (DataGridViewColumn col in grid.Columns)
                col.HeaderCell.SortGlyphDirection = SortOrder.None;
        }
        finally
        {
            loading = false;
        }

        SelectionStatus();
        Calculate();
        if (edit)
        {
            grid.Focus();
            grid.BeginEdit(true);
        }
    }

    static string Value(DataGridViewRow r, int i) => Convert.ToString(r.Cells[i].Value)!.Trim();
    static string? Optional(string value) => string.IsNullOrWhiteSpace(value) ? null : value;
    static decimal Numeric(DataGridViewRow row, int col)
    {
        if (!decimal.TryParse(Value(row, col).Replace(',', '.'), NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n) || (col == 3 ? n <= 0 : n < 0 || decimal.Round(n, 2) != n))
            throw new InvalidDataException($"{row.Index + 1} • " + (col == 3 ? "რაოდენობა უნდა იყოს დადებითი" : "ფასი უნდა იყოს არაუარყოფითი, მაქსიმუმ ორი ათწილადი"));
        return n;
    }

    StockIndex stock=new([]);
    public void StockChanged(StockIndex index){stock=index;Calculate();}

    void Calculate()
    {
        decimal amount = 0;
        bool valid = true;
        foreach (DataGridViewRow r in grid.Rows)
        {
            try
            {
                var n = Numeric(r, 3) * Numeric(r, 4);
                amount += n;
                r.Cells[5].Value = Money(n);
                r.ErrorText = "";
            }
            catch (Exception ex)when (ex is InvalidDataException or OverflowException)
            {
                r.ErrorText = ex.Message;
                r.Cells[5].Value = "—";
                valid = false;
            }
        }

        if(valid)
        {
            var warnings=stock.Warnings(grid.Rows.Cast<DataGridViewRow>().Select(r=>new ItemType{
                Article=Value(r,0),Name=Value(r,1),Unit=Value(r,2),Quantity=Numeric(r,3)}));
            foreach(var (index,message) in warnings)grid.Rows[index].ErrorText=message;
        }
        var issues=grid.Rows.Cast<DataGridViewRow>().Where(r=>r.ErrorText.Length>0).ToArray();
        warning.Visible=issues.Length>0;
        warning.Text=(valid?"ნაშთი":"შეცდომა")+" ("+issues.Length+")";
        warning.ToolTipText=string.Join(Environment.NewLine,issues.Select(r=>r.ErrorText).Distinct().Take(5));
        foreach(DataGridViewRow line in grid.Rows){
            var qty=line.Cells[3];
            qty.ToolTipText=line.ErrorText;
            qty.Style.BackColor=line.ErrorText.Length==0?Color.Empty:Classic.Match;
            qty.Style.SelectionBackColor=line.ErrorText.Length==0||Classic.Contrast?Color.Empty:Color.FromArgb(159,67,4);
        }
        amountStatus.Text = valid ? Money(amount) : "—";
        sum.Text = SumTitle + "                  " + amountStatus.Text;
    }

    public void Display(InvoiceType bill)
    {
        if (bill.Date < date.MinDate || bill.Date > date.MaxDate)
            throw new InvalidDataException("თარიღი დიაპაზონს სცდება.");
        loading = true;
        try
        {
            void Party(string prefix, PartyType party)
            {
                string? [] values = [party.TradeName, party.Name, party.TaxId, party.City, party.Address, party.Phone];
                for (int i = 0; i < 6; i++)
                    fields[prefix + PartyKeys[i]].Text = values[i];
            }

            Party("S", bill.Supplier);
            Party("C", bill.Client);
            date.Value = bill.Date;
            Number = bill.Number;
            fields["Bank"].Text = bill.BankDetails.Bank;
            fields["BankCode"].Text = bill.BankDetails.BankCode;
            fields["Account"].Text = bill.BankDetails.Account;
            fields["Note"].Text = bill.Note;
            Rows(bill.Items, []);
            workspace.AutoScrollPosition = Point.Empty;
        }
        finally
        {
            loading = false;
        }
    }

    public InvoiceType ReadInvoice()
    {
        if (!grid.EndEdit())
            throw new InvalidDataException("შეამოწმეთ სტრიქონი.");
        string T(string key) => fields[key].Text.Trim();
        PartyType Party(string prefix) => new()
        {
            Name = T(prefix + "Name"),
            TradeName = Optional(T(prefix + "TradeName")),
            TaxId = Optional(T(prefix + "TaxId")),
            City = Optional(T(prefix + "City")),
            Address = Optional(T(prefix + "Address")),
            Phone = Optional(T(prefix + "Phone"))
        };
        var b = new InvoiceType
        {
            Number = T("Number"),
            Date = Day,
            Supplier = Party("S"),
            Client = Party("C"),
            BankDetails = new()
            {
                Bank = T("Bank"),
                BankCode = T("BankCode"),
                Account = T("Account")
            },
            Note = Optional(T("Note"))
        };
        foreach (DataGridViewRow r in grid.Rows)
            b.Items.Add(new() { Article = Optional(Value(r, 0)), Name = Value(r, 1), Unit = Optional(Value(r, 2)), Quantity = Numeric(r, 3), UnitPrice = Numeric(r, 4) });
        return b;
    }

    public Product? ChooseVariant(IEnumerable<Product> matches)=>ChooseProducts(matches,false).SingleOrDefault();
    public Product[] Pick(IEnumerable<Product> catalog) => ChooseProducts(catalog,true);
    Product[] ChooseProducts(IEnumerable<Product> catalog,bool multiple)
    {
        using var dlg = new Form
        {
            Text = "პროდუქციის არჩევა",
            Size = new Size(830, 510),
            StartPosition = FormStartPosition.CenterParent,
            Font = Font
        };
        var query = new TextBox
        {
            Dock = DockStyle.Top,
            PlaceholderText = "არტიკული ან დასახელება"
        };
        var list = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            MultiSelect = multiple,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect
        };
        Classic.StyleGrid(list);
        var ok = new Button
        {
            Dock = DockStyle.Bottom,
            Image = Icons.Get(Command.Add),
            TextImageRelation = TextImageRelation.ImageBeforeText,
            Height = 34,
            DialogResult = DialogResult.OK
        };
        void Filter()
        {
            list.DataSource = catalog.Where(p => p.Code.Contains(query.Text, StringComparison.OrdinalIgnoreCase) || p.Name.Contains(query.Text, StringComparison.OrdinalIgnoreCase)).ToList();
            for (int i = 0; i < 4; i++)
                list.Columns[i].HeaderText = Headers[i == 3 ? 4 : i];
            list.Columns[4].HeaderText="ნაშთი";
            list.Columns[4].DefaultCellStyle.NullValue="—";
            list.Columns[5].HeaderText="წყარო";
            list.Columns[5].FillWeight=180;
            list.Columns[1].FillWeight = 270;
        }

        list.SelectionChanged += (_, _) =>
        {
            ok.Enabled = list.SelectedRows.Count > 0;
            ok.Text = !multiple?"არჩევა":$"დამატება ({list.SelectedRows.Count})   •   Ctrl / Shift";
        };
        query.TextChanged += (_, _) => Filter();
        list.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0)
                dlg.DialogResult = DialogResult.OK;
        };
        dlg.Controls.AddRange([list, query, ok]);
        dlg.AcceptButton = ok;
        dlg.Shown += (_, _) =>
        {
            Filter();
            query.Focus();
        };
        return dlg.ShowDialog(this) != DialogResult.OK ? [] : list.SelectedRows.Cast<DataGridViewRow>().OrderBy(r => r.Index).Select(r => (Product)r.DataBoundItem!).ToArray();
    }
}
