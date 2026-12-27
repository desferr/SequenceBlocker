using System.Drawing.Drawing2D;
using SequenceBlocker.App.Presenters;
using SequenceBlocker.App.Settings;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Model.Frames;

namespace SequenceBlocker.App.Views;

internal sealed class BorderBox : FlowLayoutPanel
{
    private readonly int _border;
    private readonly Color _color;

    public BorderBox(int width, int border, Color color)
    {
        _border = border;
        _color = color;
        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MinimumSize = new Size(width, 0);
        Padding = new Padding(border + 5);
        Margin = new Padding(0, 0, 0, 10);
        SetStyle(ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(_color, _border) { Alignment = PenAlignment.Inset };
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }
}

internal sealed class PropertiesPanel : FlowLayoutPanel
{
    private readonly System.Windows.Forms.Timer _timer = new();
    private readonly List<Action> _commits = [];
    private InspectorPresenter? _inspector;
    private FramePresenter _frames = null!;
    private EditingPresenter? _editing;
    private FrameKind _newKind = FrameKind.Opt;
    private EditorSettings _options = new();
    private BorderBox? _box;
    private bool _separate;
    private bool _busy;
    private bool _building;

    public PropertiesPanel()
    {
        FlowDirection = FlowDirection.TopDown;
        WrapContents = false;
        AutoScroll = true;
        Padding = new Padding(6);
        _timer.Tick += (_, _) =>
        {
            if (!_busy && MouseButtons == MouseButtons.None) Rebuild();
        };
        SizeChanged += (_, _) => RequestRefresh();
    }

    public void Attach(InspectorPresenter inspector, FramePresenter frames, EditingPresenter editing)
    {
        _inspector = inspector;
        _frames = frames;
        _editing = editing;
        RequestRefresh();
    }
    public void RequestRefresh()
    {
        _timer.Interval = _editing?.Settings.Editor.RefreshDelayMs ?? _options.RefreshDelayMs;
        _timer.Start();
    }

    public void Commit()
    {
        foreach (var commit in _commits.ToArray()) commit();
    }

    public void FocusFirst()
    {
        Rebuild();
        Descendants(this).FirstOrDefault(c => c is TextBox or CheckBox && c.Enabled)?.Focus();
    }
    private static IEnumerable<Control> Descendants(Control root) => root.Controls.Cast<Control>().SelectMany(c => Descendants(c).Prepend(c));

    private int ContentWidth => Math.Max(200, Width - SystemInformation.VerticalScrollBarWidth - 16);
    private int InnerWidth => ContentWidth - 2 * (_options.CardBorderWidth + 5) - 6;

    private void Do(Action action)
    {
        if (_building) return;
        _busy = true;
        try { action(); }
        finally { _busy = false; }
        RequestRefresh();
    }

    private void Rebuild()
    {
        _timer.Stop();
        var focused = Descendants(this).FirstOrDefault(c => c.Focused);
        string? focusName = focused?.Name;
        int caret = (focused as TextBox)?.SelectionStart ?? 0;
        int scroll = -AutoScrollPosition.Y;

        _building = true;
        _options = _editing?.Settings.Editor ?? _options;
        SuspendLayout();
        _commits.Clear();
        _box = null;
        foreach (var c in Controls.Cast<Control>().ToArray()) c.Dispose();
        Build();
        ResumeLayout();
        AutoScrollPosition = new Point(0, scroll);
        _building = false;

        if (!string.IsNullOrEmpty(focusName) && Descendants(this).FirstOrDefault(c => c.Name == focusName) is { } again)
        {
            again.Focus();
            if (again is TextBox t) t.SelectionStart = Math.Min(caret, t.TextLength);
        }
    }
    private void Build()
    {
        if (_editing is null || _inspector?.Editor is not { } editor) Add(Text_("Open or create a diagram."));
        else if (_editing.SelectedFrame is { } frame) BuildFrame(frame);
        else if (_editing.SelectedCell is not { } cell)
        {
            if (editor.Canvas.MainFrame is { } main) BuildMain(main);
        }
        else
        {
            var area = _editing.SelectedArea!.Value;
            if (area.Width * area.Height > 1) Add(Text_($"Area: {area.Width} x {area.Height} cells", bold: true));
            else BuildCell(cell);
            BuildAddFrame(area);
        }
    }
    private void BuildCell(Point cell)
    {
        var block = _inspector!.BlockAt(cell);
        Add(Text_($"Cell ({cell.X}, {cell.Y}): " + block switch
        {
            Activity a => $"Activity {a.Type}",
            Lifeline l => $"Lifeline {l.Type}",
            _ => "empty"
        }, bold: true));

        if (block is Lifeline { ObjectInfo: { } info })
        {
            StartBox("Object");
            var cls = Field("Class", "class", info.Class);
            var name = Field("Name (optional)", "name", info.Name);
            Bind([cls, name], () => _inspector.SetObjectInfo(cell, cls.Text, name.Text));
            _box = null;
            return;
        }

        var slots = _inspector.Slots(cell);
        if (block is null || slots.Count == 0) return;

        StartBox("Connections");
        Add(new SlotDiagram(block, slots, InnerWidth, _options, (slot, on) => Do(() => _inspector.SetSlot(cell, slot, on))));

        foreach (var s in slots.Where(s => s.Reason is not null))
        {
            var reason = Text_($"{s.Slot}: {s.Reason}");
            reason.ForeColor = SystemColors.GrayText;
            Add(reason);
        }

        foreach (var s in slots.Where(s => s.Message is not null)) MessageBox_(cell, s);
        _box = null;
    }
    private void BuildAddFrame(Rectangle area)
    {
        StartBox("New frame");
        var kind = new ComboBox { Name = "new.kind", DropDownStyle = ComboBoxStyle.DropDownList, Width = InnerWidth };
        foreach (var k in Enum.GetValues<FrameKind>().Where(k => k != FrameKind.Main)) kind.Items.Add(k);
        kind.SelectedItem = _newKind;
        kind.SelectedIndexChanged += (_, _) => _newKind = (FrameKind)kind.SelectedItem!;
        Param("Kind", kind);
        Add(Button_("Add frame", () => _frames.Create(_newKind, area)));
        _box = null;
    }
    private void BuildFrame(Frame frame)
    {
        if (frame is MainFrame main)
        {
            BuildMain(main);
            return;
        }

        StartBox($"Frame: {frame.FrameType}");
        switch (frame)
        {
            case RefFrame r: 
                BuildRef(r); 
                break;
            case AltFrame a:
                BuildAlt(a);
                break;
            case OptFrame o:
                BuildCondition(frame, o.Condition);
                break;
            case LoopFrame l:
                BuildCondition(frame, l.Condition);
                break;
            case BreakFrame b:
                BuildCondition(frame, b.Condition);
                break;
        }
        Group();
        BuildBounds(frame);
        Group();
        Add(Button_("Delete frame", () => _editing!.DeleteSelected()));
        _box = null;
    }
    private void BuildCondition(Frame frame, string value)
    {
        var box = Field("Condition", "frame.condition", value);
        Bind([box], () => _frames.SetCondition(Current(frame), box.Text));
    }
    private void BuildRef(RefFrame frame)
    {
        var name = Field("Method", "ref.name", frame.Name);
        var caller = Field("Called by", "ref.caller", frame.CalledBy ?? "");
        var result = Field("Result variable", "ref.result", frame.Result ?? "");
        Group();
        Param("Arguments");
        List<TextBox[]> args = [];
        void Apply() => _frames.SetRef(Current(frame), name.Text, caller.Text, args.Select(r => r[0].Text).ToList(), result.Text);

        args = Rows("ref.arg", (frame.Arguments ?? []).Select(a => new[] { a }), 1, false, Apply);
        Bind([name, caller, result], Apply);
    }
    private void BuildAlt(AltFrame frame)
    {
        var conditions = new List<TextBox>();
        var starts = new List<TextBox>();
        int top = frame.FromCell.PosY;

        bool Ready() => starts.All(r => int.TryParse(r.Text, out _));
        void Apply() => _frames.SetAlt(Current(frame), starts.Select(r => int.Parse(r.Text) - top).ToList(), conditions.Select(c => c.Text).ToList());

        for (int i = 0; i < frame.CondAmount; i++)
        {
            int segment = i;
            if (i > 0) Group();
            Add(Text_($"Segment {i + 1}", bold: true));
            _separate = false;
            conditions.Add(Field("Condition (empty = else)", $"alt.cond{i}", frame.Conditions[i]));
            if (i > 0) starts.Add(Field("Starts at row", $"alt.row{i}", (top + frame.Delimiters[i - 1]).ToString()));
            if (frame.CondAmount > 2) Add(Button_("Remove segment", () => _frames.RemoveSegment(Current(frame), segment)));
        }
        Group();
        Add(Button_("Add segment", () => _frames.AddSegment(Current(frame))));
        Bind([.. conditions, .. starts], Apply, Ready);
    }
    private void BuildBounds(Frame frame)
    {
        var x1 = Field("From column", "b.x1", frame.FromCell.PosX.ToString());
        var y1 = Field("From row", "b.y1", frame.FromCell.PosY.ToString());
        var x2 = Field("To column", "b.x2", frame.ToCell.PosX.ToString());
        var y2 = Field("To row", "b.y2", frame.ToCell.PosY.ToString());
        TextBox[] all = [x1, y1, x2, y2];

        Bind(all, () => _frames.SetBounds(Current(frame), Rectangle.FromLTRB(int.Parse(x1.Text), int.Parse(y1.Text), int.Parse(x2.Text) + 1, int.Parse(y2.Text) + 1)), () => all.All(b => int.TryParse(b.Text, out _)));
    }
    private void BuildMain(MainFrame main)
    {
        StartBox("Main frame (sd)");
        var name = Field("Method", "main.name", main.Name);
        var caller = Field("Called by", "main.caller", main.CalledBy);
        var result = Field("Result type", "main.result", main.ResultType);
        Group();
        Param("Arguments (name, type)");
        List<TextBox[]> args = [];

        bool Ready() => args.All(r => string.IsNullOrWhiteSpace(r[0].Text) == string.IsNullOrWhiteSpace(r[1].Text));
        void Apply() => _frames.SetMain(name.Text, caller.Text, args.Select(r => (r[0].Text, r[1].Text)).ToList(), result.Text);

        args = Rows("main.arg", main.Arguments.Select(a => new[] { a.Name, a.Type }), 2, false, Apply, Ready);
        Bind([name, caller, result], Apply, Ready);
        _box = null;
    }

    private void Bind(IReadOnlyList<TextBox> boxes, Action apply, Func<bool>? ready = null)
    {
        bool dirty = false;
        void Commit()
        {
            if (!dirty || _building || ready?.Invoke() == false) return;
            dirty = false;
            Do(apply);
        }
        _commits.Add(Commit);

        foreach (var box in boxes)
        {
            box.TextChanged += (_, _) => dirty = true;
            box.Leave += (_, _) => Commit();
            box.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter) Commit();
                else if (e.KeyCode == Keys.Escape) { dirty = false; RequestRefresh(); }
                else return;
                e.SuppressKeyPress = true;
            };
        }
    }
    private Label Text_(string text, bool bold = false) => new() { Text = text, AutoSize = true, MaximumSize = new Size(_box is null ? ContentWidth : InnerWidth, 0), Font = bold ? new Font(Font, FontStyle.Bold) : Font };
    private static TextBox Box(string name, string text, int width, bool readOnly) => new() { Name = name, Text = text, ReadOnly = readOnly, Width = width };
    private T Current<T>(T captured) where T : Frame => _editing!.SelectedFrame as T ?? captured;
    private TextBox Field(string label, string name, string value, bool readOnly = false)
    {
        var box = Box(name, value, InnerWidth, readOnly);
        Param(label, box);
        return box;
    }
    private Button Button_(string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true };
        button.Click += (_, _) => Do(action);
        return button;
    }
    private void MessageBox_(Point cell, SlotInfo slot)
    {
        var message = slot.Message!;
        var pair = _inspector!.Pair(cell, slot);
        bool locked = pair.Source is not null;
        var data = pair.Source ?? message;

        StartBox(slot.Slot.ToString());
        var type = new ComboBox { Name = $"{slot.Slot}.type", DropDownStyle = ComboBoxStyle.DropDownList, Width = InnerWidth };
        foreach (var t in _inspector.AllowedTypes(cell, slot)) type.Items.Add(t);
        type.SelectedItem = message.Type;
        Param("Type", type);

        TextBox? name = null;
        TextBox? variable = null;
        List<TextBox[]> rows = [];

        void Apply() => _inspector.Update(cell, slot.Slot, (MessageType)type.SelectedItem!, locked ? message.Name : name?.Text ?? message.Name, locked || !InspectorPresenter.HasArguments(message.Type) ? message.Arguments : rows.Select(r => r[0].Text).ToList(), variable?.Text ?? message.ResultVariable);

        type.SelectionChangeCommitted += (_, _) => Do(Apply);

        bool hasName = InspectorPresenter.HasName(data.Type);
        bool hasArguments = InspectorPresenter.HasArguments(data.Type) && (!locked || data.Arguments.Count > 0);
        if (hasName || hasArguments) Group();

        if (hasName) name = Field(data.Type.IsCall() ? "Method" : "Value", $"{slot.Slot}.name", data.Name, locked);
        if (hasArguments)
        {
            Param("Arguments");
            rows = Rows($"{slot.Slot}.arg", data.Arguments.Select(a => new[] { a }), 1, locked, Apply);
        }
        if (data.Type.IsInlineSource()) variable = Field("Result variable", $"{slot.Slot}.var", data.ResultVariable ?? "", locked);
        if (!locked) Bind(new[] { name, variable }.OfType<TextBox>().ToList(), Apply);

        if (pair.Paired)
        {
            Group();
            Add(Text_(locked ? "Edit this arrow at its source." : "Paired."));
        }
        else if (pair.Targets.Count > 0)
        {
            Group();
            var targets = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = InnerWidth };
            foreach (var t in pair.Targets) targets.Items.Add(t);
            targets.SelectedIndex = 0;
            Param("Pair with", targets);
            Add(Button_("Add pair", () => _inspector.AddPair(cell, slot.Slot, ((PairTarget)targets.SelectedItem!).Column)));
        }
        else if (InspectorPresenter.PairType(message.Type) is not null)
        {
            Group();
            Add(Text_("No pair: add an activity in this row."));
        }
        else if (message.Type == MessageType.Create)
        {
            Group();
            Add(Text_("Needs a Newborn lifeline to the right."));
        }
    }
    private List<TextBox[]> Rows(string prefix, IEnumerable<string[]> values, int columns, bool locked, Action apply, Func<bool>? ready = null)
    {
        var rows = new List<TextBox[]>();
        int width = (InnerWidth - 6 * (columns - 1)) / columns;
        var list = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Margin = Padding.Empty };
        Add(list);

        void AddRow(string[]? value)
        {
            var boxes = Enumerable.Range(0, columns).Select(i => Box($"{prefix}{rows.Count}.{i}", value?[i] ?? "", width, locked)).ToArray();
            rows.Add(boxes);
            var line = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty };
            line.Controls.AddRange(boxes);
            list.Controls.Add(line);

            foreach (var box in boxes)
            {
                box.TextChanged += (_, _) =>
                {
                    if (rows[^1].Contains(box) && box.TextLength > 0) AddRow(null);
                };
            }
            Bind(boxes, apply, ready);
        }
        foreach (var v in values) AddRow(v);
        if (!locked) AddRow(null);
        return rows;
    }
    private void Add(Control control) => (_box ?? (Control)this).Controls.Add(control);
    private void StartBox(string title)
    {
        _box = new BorderBox(ContentWidth, _options.CardBorderWidth, _options.StrongLineColor);
        Controls.Add(_box);
        Add(Text_(title, bold: true));
        Group();
    }
    private void Line(int thickness, Color color) => Add(new Panel { Size = new Size(InnerWidth, thickness), BackColor = color, Margin = new Padding(3, 5, 3, 5) } );
    private void Group()
    {
        Line(_options.GroupLineWidth, _options.StrongLineColor);
        _separate = false;
    }
    private void Param(string label, Control? editor = null)
    {
        if (_separate) Line(_options.ParameterLineWidth, _options.WeakLineColor);
        Add(Text_(label));
        if (editor is not null) Add(editor);
        _separate = true;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}