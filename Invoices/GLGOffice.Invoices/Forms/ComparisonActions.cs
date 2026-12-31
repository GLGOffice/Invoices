// Shared by the two standalone WinForms hosts. The caller owns the decisions
// and decides which value (if any) is written after confirmation.
internal enum ValueMark { Original, Accepted, Discarded, Skipped }

internal static class ComparisonStyle
{
    internal static readonly Font Strike = new(Luna.Body,FontStyle.Strikeout);
    internal static (Font Font, Color Ink, Color Paper) Colors(ValueMark mark, Color paper)
    {
        var (font,ink,tint) = mark switch {
            ValueMark.Accepted => (Luna.Bold,Color.FromArgb(15,91,38),Luna.Green),
            ValueMark.Discarded => (Strike,Color.FromArgb(151,32,26),Luna.Red),
            ValueMark.Skipped => (Luna.Body,Luna.Ink,Luna.Blue),
            _ => (Luna.Body,Luna.Ink,paper)
        };
        return Luna.Contrast ? (font,SystemColors.WindowText,SystemColors.Window) :
            (font,ink,mark==ValueMark.Original ? paper : Luna.Mix(Color.White,tint,14));
    }

    internal static string Description(ValueMark mark) => mark switch {
        ValueMark.Accepted => L.English ? "Accepted" : "მიღებულია",
        ValueMark.Discarded => L.English ? "Discarded" : "უარყოფილია",
        ValueMark.Skipped => L.English ? "Skipped" : "გამოტოვებულია",
        _ => ""
    };
}

internal sealed class ComparisonValue : Label
{
    [System.ComponentModel.DefaultValue(true)]
    internal bool HasValue {get; init;} = true;
    internal ValueMark Mark {get; private set;}
    internal void Preview(ValueMark mark, Color stripe)
    {
        // An em dash is a placeholder, never a discarded value.
        Mark = HasValue || mark==ValueMark.Skipped ? mark : ValueMark.Original;
        (Font,ForeColor,BackColor) = ComparisonStyle.Colors(Mark,stripe);
        AccessibleDescription = ComparisonStyle.Description(Mark);
    }
}

internal sealed record ComparisonOption<T>(T Key,string Title,string Description,Image Icon,bool Enabled=true);

// Native buttons retain keyboard focus, screen-reader names and Space activation.
// Undo occupies the same cell as the three actions, including in a wrapped row.
internal class ComparisonActions<T> : Panel where T : struct, Enum
{
    readonly ComparisonOption<T>[] options;
    readonly ToolTip hints;
    readonly string caption;
    readonly Color stripe;
    internal readonly ComparisonValue Local, Other;
    internal readonly Dictionary<T,RaisedButton> Commands = [];
    internal readonly RaisedButton Undo;
    internal event Action<T?>? Chosen;
    internal event Action? Activated;

    internal ComparisonActions(string caption, ComparisonValue local, ComparisonValue other,
        ComparisonOption<T>[] options, Image undo, ToolTip hints)
    {
        this.options=options;
        this.caption=caption;
        this.hints=hints;
        Local=local;
        Other=other;
        BackColor=stripe=local.BackColor;
        Dock=DockStyle.Fill;
        Margin=Padding.Empty;
        TabStop=false;
        AccessibleName=caption;
        Enter+=(_,_)=>Activated?.Invoke();
        for (int i=0;i<options.Length;i++) {
            var option=options[i];
            var command=new RaisedButton {
                Image=option.Icon, TabIndex=i, Enabled=option.Enabled,
                Tint=option.Enabled ? Tint(i) : SystemColors.ControlDark,
                AccessibleName=option.Title+" • "+caption, AccessibleDescription=option.Description,
                Margin=Padding.Empty, TextImageRelation=TextImageRelation.ImageBeforeText
            };
            hints.SetToolTip(command,option.Description);
            command.Click+=(_,_)=>Chosen?.Invoke(option.Key);
            Commands.Add(option.Key,command);
            Controls.Add(command);
        }
        Undo=new RaisedButton {
            Image=undo, Text=L.English ? "Undo" : "გაუქმება", Font=Luna.Toolbar, Visible=false, TabIndex=0,
            TextImageRelation=TextImageRelation.ImageBeforeText
        };
        Undo.Click+=(_,_)=>Chosen?.Invoke(null);
        Controls.Add(Undo);
        Resize+=(_,_)=>PositionButtons();
        PositionButtons();
    }

    internal static Color Tint(int index) => index switch { 0=>Luna.Red, 1=>Luna.Blue, 2=>Luna.Green,
        _=>throw new ArgumentOutOfRangeException(nameof(index)) };

    void PositionButtons()
    {
        int gap=LogicalToDeviceUnits(3);
        int w=Math.Max(1,(ClientSize.Width-4*gap)/3);
        int h=Math.Min(ClientSize.Height,LogicalToDeviceUnits(24));
        int x=(ClientSize.Width-3*w-2*gap)/2, y=Luna.CenterY(ClientRectangle,h);
        for (int i=0;i<options.Length;i++)
            Commands[options[i].Key].SetBounds(x+i*(w+gap),y,w,h);
        Undo.SetBounds(x,y,3*w+2*gap,h);
    }

    internal void Preview(T? choice, bool focus=false, T? previous=null)
    {
        int index=Array.FindIndex(options, o=>o.Key.Equals(choice));
        if (index>=0) {
            Undo.AccessibleName=Undo.Text+" • "+options[index].Title+" • "+caption;
            hints.SetToolTip(Undo,Undo.AccessibleName);
            Undo.Visible=true;
            if (focus) Undo.Focus();
            foreach (var button in Commands.Values) button.Visible=false;
        } else {
            foreach (var button in Commands.Values) button.Visible=true;
            if (focus && previous is {} last) Commands[last].Focus();
            Undo.Visible=false;
        }
        var (left,right)=index switch {
            0=>(ValueMark.Accepted,ValueMark.Discarded),
            1=>(ValueMark.Skipped,ValueMark.Skipped),
            2=>(ValueMark.Discarded,ValueMark.Accepted),
            _=>(ValueMark.Original,ValueMark.Original)
        };
        Local.Preview(left,stripe);
        Other.Preview(right,stripe);
    }
}
