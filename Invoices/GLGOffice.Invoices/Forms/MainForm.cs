using GLGOffice.Invoices.Models;
using GLGOffice.Invoices.Presentation;
using GLGOffice.Invoices.Services;

namespace GLGOffice.Invoices.Forms;
public partial class MainForm : Form, IInvoiceView
{
    static string[] Headers =>  [L.Sku, L.ProductName, L.UnitLabel, L.Quantity, L.UnitPrice, L.Amount];
    static readonly Color Ink = Color.Black, Pale = Color.FromArgb(249,251,253);
    static readonly string[] PartyKeys = ["TradeName", "Name", "TaxId", "City", "Address", "Phone"];
    static string[] PartyLabels =>  [L.Brand, L.LegalName, L.VATID, L.City, L.Address, L.Phone];
    static string SumTitle => L.TotalIncludingVAT;
    readonly Bitmap logo;
    bool loading;
    Func<string, Product?> lookup = _ => null;
    public event Action<Command> Requested = delegate
    {
    };
    public event Action Changed = delegate
    {
    };
    public DateTime Day => date.Value.Date;

    [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
    public string Number { set => fields["Number"].Text = value; }
    public int SortColumn => sort.SelectedIndex;
    public int[] Selection => grid.SelectedRows.Cast<DataGridViewRow>().Select(r => r.Index).Order().ToArray();

    public void Lookup(Func<string, Product?> find) => lookup = find;
    readonly ICloudAddon cloud;
    readonly ToolbarCommand[] tools;
    public MainForm(IEnumerable<IOfficeAddon> addons,ICloudAddon cloudAddon)
    {
        cloud=cloudAddon;tools=addons.SelectMany(x=>x.Commands).ToArray();
        using var stream = Documents.Asset("Assets.Logo.png");
        using var original = Image.FromStream(stream);
        logo = new Bitmap(original);
        InitializeComponent();
        sheet.SuspendLayout();
        BuildTools();
        BuildPage();
        BuildGrid();
        PlaceFields();
        sheet.ResumeLayout();
        var about=new ToolStripMenuItem(L.About,Icons.Get("Help"),(_,_)=>MessageBox.Show(this,
            "GLGOffice Invoices • XML v1\n\nFatCow Farm-Fresh Icons • CC BY 3.0\nhttps://www.fatcow.com/free-icons\nPDFsharp • DejaVu Sans • Noto Sans",Text));
        BuildChrome(about);
        bar.SizeChanged+=(_,_)=>FitCommands();
        actions.SizeChanged+=(_,_)=>FitCommands();
        Shown+=(_,_)=>FitCommands();
        workspace.Resize += (_, _) => PlaceFields();
        pageArea.Resize += (_, _) => CenterSheet();
        Shown += (_, _) => CenterSheet();
    }

    void CenterSheet()
    {
        sheet.Location = new Point(Math.Max(0,(pageArea.ClientSize.Width-sheet.Width)/2),LogicalToDeviceUnits(10));
    }

    void BuildTools()
    {
        void Add(ToolStrip t, Command c, string title, bool compact = false,string? icon=null)
        {
            var button = new ToolStripButton(title, Icons.Get(icon??c.ToString()), (_, _) => Requested(c))
            {
                DisplayStyle = compact ? ToolStripItemDisplayStyle.Image : ToolStripItemDisplayStyle.ImageAndText,
                ToolTipText = title,
                Padding = new Padding(3, 3, 3, 3),
                AccessibleName = title
            };
            buttons[c] = button;
            t.Items.Add(button);
        }

        Add(bar, Command.EditInvoice,L.EditInvoice);
        Add(bar,Command.CustomerHistory,L.ClientHistory,false,"Time");
        buttons[Command.EditInvoice].Available=buttons[Command.CustomerHistory].Available=false;
        Add(bar,Command.Register,L.Register,false,"Register");
        bar.Items.Add(new ToolStripSeparator());
        Add(bar, Command.New, L.New);
        Add(bar, Command.Open, L.Open);
        Add(bar, Command.Save, L.Save);
        Add(bar, Command.SaveAs, L.SaveAsDialog, true);
        bar.Items.Add(new ToolStripSeparator());
        Add(bar,Command.Clients,L.Client,false,"Client");
        Add(bar,Command.Prices,L.Prices,false,"Bank");
        buttons[Command.Clients].ToolTipText=L.ChooseClientF3;
        buttons[Command.Prices].ToolTipText=L.ClientPricesF4;
        bar.Items.Add(new ToolStripSeparator());
        Add(bar,Command.Pdf,"PDF");
        Add(bar, Command.Preview, L.Preview,true);
        Add(bar, Command.Print, L.Print,true);
        bar.Items.Add(new ToolStripSeparator());
        foreach(var tool in tools)
        {
            Command command=tool.Action switch{AddonAction.Connect=>Command.Cloud,AddonAction.SelectCatalog=>Command.Source,AddonAction.RefreshCatalog=>Command.Refresh,_=>throw new NotSupportedException()};
            Add(bar,command,tool.Label,tool.Compact,tool.Icon);
        }
        Add(bar, Command.Folder, L.PDFFolder,true);
        Add(bar, Command.Profile, L.SaveSellerProfile,true);
        actions.SetBounds(24, 347, 880, 32);
        sheet.Controls.Add(actions);
        Add(actions, Command.Pick, L.ProductsF2);
        Add(actions, Command.Add, L.AddRow);
        actions.Items.Add(new ToolStripSeparator());
        Add(actions,Command.DuplicateRows,L.DuplicateRows,true,"DuplicateRows");
        actions.Items.Add(new ToolStripSeparator());
        Add(actions, Command.Top, L.MoveToTop, true);
        Add(actions, Command.Up, L.MoveUp, true);
        Add(actions, Command.Down, L.MoveDown, true);
        Add(actions, Command.Bottom, L.MoveToBottom, true);
        Add(actions, Command.Delete, L.Delete);
        buttons[Command.Delete].Alignment=ToolStripItemAlignment.Right;
        actions.Items.Add(new ToolStripSeparator());
        sort.Items.AddRange(Headers);
        sort.SelectedIndex = 0;
        sort.Width = 140;
        actions.Items.Add(new ToolStripLabel(L.SortBy){Name="SortLabel"});
        actions.Items.Add(new ToolStripControlHost(sort) { AutoSize = false, Width = 146 });
        Add(actions, Command.Asc, L.Ascending, true);
        Add(actions, Command.Desc, L.Descending, true);
        strip.Items.AddRange(new ToolStripItem[] { fileStatus, sourceStatus, rowStatus, amountStatus });
        fileStatus.Image = Icons.Get("File");
        sourceStatus.Image = Icons.Get(Command.Source);
        rowStatus.Image = Icons.Get("Items");
        amountStatus.Image = Icons.Get("Bank");
        sourceStatus.IsLink = true;
        sourceStatus.Click += (_, _) => Requested(Command.Source);
    }

    bool fitting;
    void FitCommands()
    {
        if(fitting||IsDisposed||Disposing)return;
        fitting=true;
        try
        {
            Fit(bar,[Command.Source,Command.New,Command.Open,Command.Save,Command.Cloud,Command.Pdf,Command.Prices,Command.Clients]);
            Fit(actions,[Command.Add,Command.Delete,Command.Pick]);
        }
        finally{fitting=false;}

        void Fit(ToolStrip strip,Command[] compactOrder)
        {
            strip.SuspendLayout();
            try
            {
                var labels=compactOrder.Where(buttons.ContainsKey).Select(c=>buttons[c]).ToArray();
                foreach(var b in labels)b.DisplayStyle=ToolStripItemDisplayStyle.ImageAndText;
                var sortLabel=strip.Items["SortLabel"];
                if(sortLabel!=null)sortLabel.Available=true;
                int Used()=>strip.Items.Cast<ToolStripItem>().Where(i=>i.Available)
                    .Sum(i=>(i.AutoSize?i.GetPreferredSize(Size.Empty).Width:i.Width)+i.Margin.Horizontal);
                int available=strip.ClientSize.Width-strip.Padding.Horizontal-LogicalToDeviceUnits(16);
                if(sortLabel!=null&&Used()>available)sortLabel.Available=false;
                foreach(var button in labels)
                {
                    if(Used()<=available)break;
                    button.DisplayStyle=ToolStripItemDisplayStyle.Image;
                }
            }
            finally{strip.ResumeLayout();}
        }
    }

    Label Caption(string text, int x, int y, int w, int h, Color bg, float size = 9, ContentAlignment align = ContentAlignment.MiddleLeft)
    {
        var l = new Label
        {
            Text = text,
            TextAlign = align,
            BackColor = bg,
            ForeColor = bg == Ink ? Color.White : Ink,
            Font = new Font("Segoe UI", size, FontStyle.Bold),
            UseMnemonic = false,
            Padding = new Padding(3, 0, 3, 0)
        };
        if(text==L.Date || text==L.Number || y>=593)l.BorderStyle=BorderStyle.FixedSingle;
        l.SetBounds(x, y, w, h);
        sheet.Controls.Add(l);
        return l;
    }

    TextBox Field(string key, string hint, int x, int y, int w, int h = 22, float size = 9, FontStyle style = FontStyle.Regular)
    {
        var frame = new Panel
        {
            BackColor = Classic.Contrast?SystemColors.Window:Pale,
            Padding = new Padding(0, 0, 0, 1)
        };
        frame.SetBounds(x, y, w, h);
        var t = fields[key] = new TextBox
        {
            BorderStyle = BorderStyle.None,
            AutoSize = false,
            Font = new Font("Segoe UI", size, style),
            ForeColor = SystemColors.WindowText,
            BackColor = Classic.Contrast?SystemColors.Window:Pale,
            AccessibleName = hint,
            PlaceholderText = hint,
            Name = key,
            Multiline = key == "Note",
            AcceptsReturn = key == "Note"
        };
        t.Dock = DockStyle.Fill;
        if (t.Multiline)
            t.ScrollBars = ScrollBars.Vertical;
        t.Enter += (_, _) =>
        {
            frame.BackColor=t.BackColor=Classic.Contrast?SystemColors.Window:Color.FromArgb(231,243,255);
            frame.Invalidate();
        };
        t.Leave += (_, _) =>
        {
            frame.BackColor=t.BackColor=Classic.Contrast?SystemColors.Window:Pale;
            frame.Invalidate();
        };
        frame.Paint+=(_,e)=>{
            var line=Classic.Contrast?SystemColors.WindowText:Color.FromArgb(204,217,230);
            var focus=Classic.Contrast?SystemColors.Highlight:Color.FromArgb(18,85,169);
            if(t.Focused)ControlPaint.DrawBorder(e.Graphics,frame.ClientRectangle,focus,ButtonBorderStyle.Solid);
            else
            {
                using var pen=new Pen(line);
                e.Graphics.DrawLine(pen,0,frame.Height-1,frame.Width-1,frame.Height-1);
            }
        };
        t.TextChanged += (_, _) => Touch();
        hints.SetToolTip(t, hint);
        frame.Controls.Add(t);
        sheet.Controls.Add(frame);
        return t;
    }

    void Touch()
    {
        if (!loading)
            Changed();
    }

    string? activeSource, pdfFolder;
    int productCount;
    public void Status(string? file, bool dirty, string? source, int count, string? folder)
    {
        activeSource=source; productCount=count; pdfFolder=folder;
        activeFile=file;pending=dirty;UpdateHeader();
        fileStatus.Text = (dirty ? "* " : "") + (file == null ? L.NewInvoice : Path.GetFileName(file));
        fileStatus.ToolTipText = file;
        Text = fileStatus.Text + " — GLGOffice Invoices";
        sourceStatus.Text = count == 0 ? L.ChooseInventory : L.Inventory + count;
        sourceStatus.ToolTipText = source;
        buttons[Command.Folder].ToolTipText = L.PDFFolder + (folder==null?"":Environment.NewLine+folder);
    }

    public bool Confirm(string question) => MessageBox.Show(this, question, Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    public void Error(string message) => MessageBox.Show(this, message, Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    public string? Choose(Command command, string suggestion)
    {
        if (command == Command.Folder)
        {
            using var f = new FolderBrowserDialog
            {
                SelectedPath = suggestion,
                Description = L.ChooseThePDFFolderThatContainsThe,
                UseDescriptionForTitle = true
            };
            return f.ShowDialog(this) == DialogResult.OK ? f.SelectedPath : null;
        }

        using FileDialog dialog = command == Command.SaveAs ? new SaveFileDialog() : new OpenFileDialog();
        dialog.Filter = command == Command.Source ? "Excel|*.xlsx;*.xlsm" : "Invoice XML|*.xml";
        if(command!=Command.Source){dialog.InitialDirectory=library;dialog.RestoreDirectory=true;}
        dialog.FileName = suggestion;
        return dialog.ShowDialog(this) == DialogResult.OK ? dialog.FileName : null;
    }

    protected override bool ProcessCmdKey(ref Message m, Keys keys)
    {
        if(keys==(Keys.Alt|Keys.G)){FindRegisteredClient();return true;}
        if(keys==(Keys.Alt|Keys.L)){language.Open();return true;}
        if(keys==(Keys.Alt|Keys.R)&&rs.Enabled)
        {
            ActivateLookup();
            return true;
        }
        Command? c = keys switch
        {
            Keys.F8 => Command.Register,
            Keys.Control | Keys.H => Command.CustomerHistory,
            Keys.Control | Keys.E => Command.Pdf,
            Keys.Control | Keys.F2 => Command.Preview,
            Keys.Control | Keys.Shift | Keys.S => Command.SaveAs,
            Keys.Control | Keys.D when grid.ContainsFocus => Command.DuplicateRows,
            Keys.Control | Keys.N => Command.New,
            Keys.Control | Keys.S => Command.Save,
            Keys.Control | Keys.O => Command.Open,
            Keys.Control | Keys.P => Command.Print,
            Keys.F2 => Command.Pick,
            Keys.F3 => Command.Clients,
            Keys.F4 => Command.Prices,
            Keys.Control | Keys.Insert => Command.Add,
            Keys.Alt | Keys.Up => Command.Up,
            Keys.Alt | Keys.Down => Command.Down,
            Keys.Delete when grid.Focused && !grid.IsCurrentCellInEditMode => Command.Delete,
            _ => null
        };
        if (c == null)
            return base.ProcessCmdKey(ref m, keys);
        Requested(c.Value);
        return true;
    }
}
