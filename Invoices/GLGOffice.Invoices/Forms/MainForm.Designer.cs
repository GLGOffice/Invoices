namespace GLGOffice.Invoices.Forms;
partial class MainForm
{
    readonly Panel workspace = new()
    {
        Dock = DockStyle.Fill,
        AutoScroll = true,
        BackColor = Color.FromArgb(218, 224, 230)
    };
    // Scroll only the docked page. Centering the sheet must not change the viewport's scroll range.
    readonly Panel pageArea = new() { Dock = DockStyle.Top };
    readonly Panel sheet = new()
    {
        BackColor = SystemColors.Window,
        Size = new Size(930, 764),
        BorderStyle = BorderStyle.FixedSingle
    };
    readonly ToolStrip bar = new()
    {
        GripStyle = ToolStripGripStyle.Hidden,
        Padding = new Padding(4, 3, 4, 3)
    };
    readonly ToolStrip actions = new()
    {
        GripStyle = ToolStripGripStyle.Hidden,
        Dock = DockStyle.None,
        AutoSize = false,
        BackColor = Color.FromArgb(241, 244, 247)
    };
    readonly StatusStrip strip = new()
    {
        ShowItemToolTips = true
    };
    readonly ToolStripStatusLabel fileStatus = new()
    {
        Spring = true,
        TextAlign = ContentAlignment.MiddleLeft
    };
    readonly ToolStripStatusLabel sourceStatus = new(), rowStatus = new(), amountStatus = new();
    readonly DataGridView grid = new();
    readonly ToolTip hints = new();
    readonly DateTimePicker date = new()
    {
        Format = DateTimePickerFormat.Custom,
        CustomFormat = "dd.MM.yyyy"
    };
    readonly Label sum = new();
    readonly ComboBox sort = new()
    {
        DropDownStyle = ComboBoxStyle.DropDownList
    };
    readonly Dictionary<string, TextBox> fields = new();
    readonly Dictionary<Presentation.Command, ToolStripButton> buttons = new();
    void InitializeComponent()
    {
        SuspendLayout();
        AutoScaleMode = AutoScaleMode.Dpi;
        AutoScaleDimensions = new SizeF(96, 96);
        Font = new Font("Segoe UI", 9);
        ClientSize = new Size(1060, 850);
        MinimumSize = new Size(720, 500);
        StartPosition = FormStartPosition.CenterScreen;
        Text = "GLGOffice • Invoices";
        pageArea.Controls.Add(sheet);
        workspace.Controls.Add(pageArea);
        Controls.Add(workspace);
        Controls.Add(bar);
        Controls.Add(strip);
        ResumeLayout(true);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            lookupRequest?.Cancel();
            lookupIcon.Dispose();
            cancelIcon.Dispose();
            hints.Dispose();
            logo.Dispose();
        }

        base.Dispose(disposing);
    }
}
