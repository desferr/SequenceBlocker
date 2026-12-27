using SequenceBlocker.App.Presenters;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Blocks;
using SequenceBlocker.Core.Model.Frames;

namespace SequenceBlocker.App.Views;

internal sealed class PropertiesPanel : FlowLayoutPanel
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 30 };
    private readonly List<Action> _commits = [];
    private InspectorPresenter? _inspector;
    private FramePresenter _frames = null!;
    private EditingPresenter _editing = null!;
    private FrameKind _newKind = FrameKind.Opt;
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
            if (_busy || MouseButtons != MouseButtons.None) return;
            Rebuild();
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
    public void RequestRefresh() => _timer.Start();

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

        _building = true;
        SuspendLayout();
        _commits.Clear();
        foreach (var c in Controls.Cast<Control>().ToArray()) c.Dispose();
        Build();
        ResumeLayout();
        _building = false;

        if (!string.IsNullOrEmpty(focusName) && Descendants(this).FirstOrDefault(c => c.Name == focusName) is { } again)
        {
            again.Focus();
            if (again is TextBox t) t.SelectionStart = Math.Min(caret, t.TextLength);
        }
    }
    private void Build()
    {
        if (_inspector?.Editor is not { } editor) Controls.Add(Text_("Open or create a diagram."));
        else if (_editing.SelectedFrame is { } frame) BuildFrame(frame);
        else if (_editing.SelectedCell is not { } cell)
        {
            if (editor.Canvas.MainFrame is { } main) BuildMain(main);
        }
        else
        {
            var area = _editing.SelectedArea!.Value;
            if (area.Width * area.Height > 1) Controls.Add(Text_($"Area: {area.Width} x {area.Height} cells", bold: true));
            else BuildCell(cell);
            BuildAddFrame(area);
        }
    }
    private void BuildCell(Point cell)
    {
        var block = _inspector!.BlockAt(cell);
        Controls.Add(Text_($"Cell ({cell.X}, {cell.Y}): " + block switch
        {
            Activity a => $"Activity {a.Type}",
            Lifeline l => $"Lifeline {l.Type}",
            _ => "empty"
        }, bold: true));

        if (block is Lifeline { ObjectInfo: { } info })
        {
            Controls.Add(Text_("Class"));
            var cls = Box("class", info.Class);
            Controls.Add(cls);
            Controls.Add(Text_("Name (optional)"));
            var name = Box("name", info.Name);
            Controls.Add(name);
            Bind([cls, name], () => _inspector.SetObjectInfo(cell, cls.Text, name.Text));
            return;
        }

        var slots = _inspector.Slots(cell);
        if (block is null || slots.Count == 0) return;

        Controls.Add(new SlotDiagram(block, slots, ContentWidth, (slot, on) => Do(() => _inspector.SetSlot(cell, slot, on))));

        foreach (var s in slots.Where(s => s.Reason is not null))
        {
            var reason = Text_($"{s.Slot}: {s.Reason}");
            reason.ForeColor = SystemColors.GrayText;
            Controls.Add(reason);
        }

        foreach (var s in slots.Where(s => s.Message is not null)) Controls.Add(Card(cell, s));
    }
    private void BuildAddFrame(Rectangle area)
    {
        Controls.Add(Text_("New frame", bold: true));
        var kind = new ComboBox { Name = "new.kind", DropDownStyle = ComboBoxStyle.DropDownList, Width = ContentWidth };
        foreach (var k in Enum.GetValues<FrameKind>().Where(k => k != FrameKind.Main)) kind.Items.Add(k);
        kind.SelectedItem = _newKind;
        kind.SelectedIndexChanged += (_, _) => _newKind = (FrameKind)kind.SelectedItem!;
        Controls.Add(kind);
        Controls.Add(Button_("Add frame", () => _frames.Create(_newKind, area)));
    }
    private void BuildFrame(Frame frame)
    {
        if (frame is MainFrame main)
        {
            BuildMain(main);
            return;
        }

        Controls.Add(Text_($"Frame: {frame.FrameType}", bold: true));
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
        BuildBounds(frame);
        Controls.Add(Button_("Delete frame", () => _editing.DeleteSelected()));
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
        Controls.Add(Text_("Arguments"));
        List<TextBox[]> args = null!;
        void Apply() => _frames.SetRef(Current(frame), name.Text, caller.Text, args.Select(r => r[0].Text).ToList(), result.Text);

        args = Rows(this, "ref.arg", (frame.Arguments ?? []).Select(a => new[] { a }), 1, ContentWidth, false, Apply);
        Bind([name, caller, result], Apply);
    }
    private void BuildAlt(AltFrame frame)
    {
        var conditions = new List<TextBox>();
        var rows = new List<TextBox>();
        int top = frame.FromCell.PosY;

        bool Ready() => rows.All(r => int.TryParse(r.Text, out _));
        void Apply() => _frames.SetAlt(Current(frame), rows.Select(r => int.Parse(r.Text) - top).ToList(), conditions.Select(c => c.Text).ToList());

        for (int i = 0; i < frame.CondAmount; i++)
        {
            int segment = i;
            Controls.Add(Text_($"Segment {i + 1}", bold: true));
            conditions.Add(Field("Condition (empty = else)", $"alt.cond{i}", frame.Conditions[i]));
            if (i > 0) rows.Add(Field("Starts at row", $"alt.row{i}", (top + frame.Delimiters[i - 1]).ToString()));
            if (frame.CondAmount > 2) Controls.Add(Button_("Remove segment", () => _frames.RemoveSegment(Current(frame), segment)));
        }
        Controls.Add(Button_("Add segment", () => _frames.AddSegment(Current(frame))));
        Bind([.. conditions, .. rows], Apply, Ready);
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
        Controls.Add(Text_("Main frame (sd)", bold: true));
        var name = Field("Method", "main.name", main.Name);
        var caller = Field("Called by", "main.caller", main.CalledBy);
        var result = Field("Result type", "main.result", main.ResultType);
        Controls.Add(Text_("Arguments (name, type)"));
        List<TextBox[]> args = null!;

        bool Ready() => args.All(r => string.IsNullOrWhiteSpace(r[0].Text) == string.IsNullOrWhiteSpace(r[1].Text));
        void Apply() => _frames.SetMain(name.Text, caller.Text, args.Select(r => (r[0].Text, r[1].Text)).ToList(), result.Text);

        args = Rows(this, "main.arg", main.Arguments.Select(a => new[] { a.Name, a.Type }), 2, ContentWidth, false, Apply, Ready);
        Bind([name, caller, result], Apply, Ready);
    }

    private Control Card(Point cell, SlotInfo slot)
    {
        var message = slot.Message!;
        var pair = _inspector!.Pair(cell, slot);
        bool locked = pair.Source is not null;
        var data = pair.Source ?? message;
        int width = ContentWidth - 16;

        var card = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(3) };
        card.Controls.Add(Text_(slot.Slot.ToString(), bold: true, width));

        var type = new ComboBox { Name = $"{slot.Slot}.type", DropDownStyle = ComboBoxStyle.DropDownList, Width = width };
        foreach (var t in _inspector.AllowedTypes(cell, slot)) type.Items.Add(t);
        type.SelectedItem = message.Type;
        card.Controls.Add(type);

        TextBox? name = null;
        TextBox? variable = null;
        List<TextBox[]> rows = [];

        void Apply() => _inspector.Update(cell, slot.Slot, (MessageType)type.SelectedItem!, locked ? message.Name : name?.Text ?? message.Name, locked || !InspectorPresenter.HasArguments(message.Type) ? message.Arguments : rows.Select(r => r[0].Text).ToList(), variable?.Text ?? message.ResultVariable);

        type.SelectionChangeCommitted += (_, _) => Do(Apply);

        if (InspectorPresenter.HasName(data.Type))
        {
            card.Controls.Add(Text_(data.Type.IsCall() ? "Method" : "Value", false, width));
            name = Box($"{slot.Slot}.name", data.Name, width, locked);
            card.Controls.Add(name);
        }

        if (InspectorPresenter.HasArguments(data.Type) && (!locked || data.Arguments.Count > 0))
        {
            card.Controls.Add(Text_("Arguments", false, width));
            rows = Rows(card, $"{slot.Slot}.arg", data.Arguments.Select(a => new[] { a }), 1, width, locked, () => Apply());
        }

        if (data.Type.IsInlineSource())
        {
            card.Controls.Add(Text_("Result variable", false, width));
            variable = Box($"{slot.Slot}.var", data.ResultVariable ?? "", width, locked);
            card.Controls.Add(variable);
        }

        var fields = new[] { name, locked ? null : variable }.OfType<TextBox>().ToList();
        if (!locked) Bind(fields, Apply);

        if (pair.Paired) card.Controls.Add(Text_(locked ? "Edit this arrow at its source." : "Paired.", false, width));
        else if (pair.Targets.Count > 0)
        {
            card.Controls.Add(Text_("Pair with", false, width));
            var targets = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = width };
            foreach (var t in pair.Targets) targets.Items.Add(t);
            targets.SelectedIndex = 0;
            var add = new Button { Text = "Add pair", AutoSize = true };
            add.Click += (_, _) => Do(() => _inspector.AddPair(cell, slot.Slot, ((PairTarget)targets.SelectedItem!).Column));
            card.Controls.Add(targets);
            card.Controls.Add(add);
        }
        else if (InspectorPresenter.PairType(message.Type) is not null) card.Controls.Add(Text_("No pair: add an activity in this row.", false, width));
        else if (message.Type == MessageType.Create) card.Controls.Add(Text_("Needs a Newborn lifeline to the right.", false, width));

        return card;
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
    private Label Text_(string text, bool bold = false, int width = 0) => new() { Text = text, AutoSize = true, MaximumSize = new Size(width > 0 ? width : ContentWidth, 0), Font = bold ? new Font(Font, FontStyle.Bold) : Font };
    private TextBox Box(string name, string text, int width = 0, bool readOnly = false) => new() { Name = name, Text = text, ReadOnly = readOnly, Width = width > 0 ? width : ContentWidth };
    private T Current<T>(T captured) where T : Frame => _editing.SelectedFrame as T ?? captured;
    private TextBox Field(string label, string name, string value)
    {
        Controls.Add(Text_(label));
        var box = Box(name, value);
        Controls.Add(box);
        return box;
    }
    private Button Button_(string text, Action action)
    {
        var button = new Button { Text = text, AutoSize = true };
        button.Click += (_, _) => Do(action);
        return button;
    }
    private List<TextBox[]> Rows(Control parent, string prefix, IEnumerable<string[]> values, int columns, int width, bool locked, Action apply, Func<bool>? ready = null)
    {
        var rows = new List<TextBox[]>();
        var list = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Margin = Padding.Empty };
        parent.Controls.Add(list);

        void AddRow(string[]? value)
        {
            var boxes = Enumerable.Range(0, columns).Select(i => Box($"{prefix}{rows.Count}.{i}", value?[i] ?? "", (width - 6 * (columns - 1)) / columns, locked)).ToArray();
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

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}