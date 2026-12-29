using System.Globalization;

// Shared source for the two standalone WinForms hosts. Use UI culture only.
// The document culture, worksheet column names and user-entered values stay intact.
internal sealed class LanguageMenu : ToolStripDropDownButton
{
    internal event Action<string>? Requested;
    internal LanguageMenu(Image globe) : base(L.English ? "English" : "ქართული", globe)
    {
        Name = "Language";
        Alignment = ToolStripItemAlignment.Right;
        Overflow = ToolStripItemOverflow.Never;
        AccessibleName = (L.English ? "Language" : "ენა") + " • " + Text;
        AccessibleDescription = ToolTipText = "ქართული / English  (Alt+L)";
        Add("ka", "ქართული");
        Add("en", "English");

        void Add(string code, string title)
        {
            var item = new ToolStripMenuItem(title) { Name = code, Checked = title == Text };
            item.Click += (_, _) => { if (!item.Checked) Requested?.Invoke(code); };
            DropDownItems.Add(item);
        }
    }

    internal void Open()
    {
        Select();
        ShowDropDown();
        DropDownItems.OfType<ToolStripMenuItem>().Single(i => i.Checked).Select();
    }

    internal void CheckAndCapture(Form owner, string name)
    {
        Application.DoEvents();
        if (!DropDown.Visible || Placement != ToolStripItemPlacement.Main ||
            Owner!.Items.Cast<ToolStripItem>().Any(item => item != this && item.Available && item.Bounds.IntersectsWith(Bounds)))
            throw new InvalidOperationException("Hidden or overlapping language selector");
        if (DropDownItems.Count != 2 || DropDownItems.OfType<ToolStripMenuItem>().Count(item => item.Checked) != 1 ||
            DropDownItems[L.English ? "en" : "ka"] is not ToolStripMenuItem { Checked:true })
            throw new InvalidOperationException("Wrong language selection");

        using var image = new Bitmap(owner.Width, owner.Height);
        owner.DrawToBitmap(image, new Rectangle(Point.Empty, owner.Size));
        var bounds = DropDown.Bounds;
        bounds.Offset(-owner.Left, -owner.Top);
        if (!new Rectangle(Point.Empty,owner.Size).Contains(bounds)) throw new InvalidOperationException("Language popup is outside the test window.");
        DropDown.DrawToBitmap(image, bounds);
        image.Save(name + "-Language.png", System.Drawing.Imaging.ImageFormat.Png);
        HideDropDown();
    }

    internal static void Use(string code)
    {
        CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo(code == "en" ? "en-GB" : "ka-GE");
    }

    internal static void Initialize(string file, string[] args)
    {
        if (args.Contains("--ui-smoke")) { Use(args.Contains("--english") ? "en" : "ka"); return; }
        try { Use(File.Exists(file) ? File.ReadAllText(file).Trim() : "ka"); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { Use("ka"); }
    }
}

// Recreate only the presentation, retaining the active session. The old view stays
// usable until its replacement has been populated. No save, reload or app restart.
internal sealed class LanguageSession<T> : ApplicationContext where T : Form
{
    readonly string file;
    readonly Func<T> create;
    readonly Func<T,bool> ready;
    readonly Action<T,T> transfer;
    readonly Action<T> attach;
    bool switching;

    internal LanguageSession(T first, string preference, Func<T> factory, Func<T,bool> validate,
        Action<T,T> copy, Action<T> bind) : base(first)
    {
        file = preference;
        create = factory;
        ready = validate;
        transfer = copy;
        attach = bind;
        Connect(first);
    }

    void Connect(T form)
    {
        var menu = form.MainMenuStrip!.Items.OfType<LanguageMenu>().Single();
        menu.Requested += code => form.BeginInvoke(new Action(() => Change(form, code)));
    }

    void Change(T old, string code)
    {
        if (switching || old.IsDisposed || old != MainForm || (code == "en") == L.English) return;
        switching = true;
        var previous = L.English ? "en" : "ka";
        T? next = null;
        try
        {
            if (!ready(old)) return;
            LanguageMenu.Use(code);
            next = create();
            next.StartPosition = FormStartPosition.Manual;
            next.Bounds = old.WindowState == FormWindowState.Normal ? old.Bounds : old.RestoreBounds;
            next.WindowState = old.WindowState;
            Connect(next);
            next.Show();
            transfer(old, next);
            attach(next);
            MainForm = next;
        }
        catch (Exception e)
        {
            LanguageMenu.Use(previous);
            next?.Dispose();
            if (file.Length == 0) throw;
            MessageBox.Show(old, e.Message, old.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        finally { switching = false; }

        // MainForm has moved to the translated window. The user has not closed
        // the document, so do not run the close/discard workflow here.
        old.Dispose();
        next.Activate();
        if (file.Length == 0) return; // in-memory UI test
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, code);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            string message = L.English ? "Language changed for this session only." : "ენა შეიცვალა მხოლოდ ამ სესიისთვის.";
            MessageBox.Show(next, message + Environment.NewLine + e.Message, next.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
