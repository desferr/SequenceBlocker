using SequenceBlocker.App.Presenters;
using SequenceBlocker.Core.Enums;
using SequenceBlocker.Core.Model.Blocks;

namespace SequenceBlocker.App.Views;

internal sealed class PropertiesPanel : FlowLayoutPanel
{
    private readonly System.Windows.Forms.Timer _timer = new() { Interval = 30 };
    private readonly List<Action> _commits = [];
    private InspectorPresenter? _inspector;
    private Func<Point?> _cell = () => null;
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

    public void Attach(InspectorPresenter inspector, Func<Point?> cell)
    {
        _inspector = inspector;
        _cell = cell;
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
        if (_inspector?.Editor is null || _cell() is not { } cell)
        {
            Controls.Add(Text_("Select a cell to edit it."));
            return;
        }

        var block = _inspector.BlockAt(cell);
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
        var args = new List<TextBox>();

        void Apply() => _inspector.Update(cell, slot.Slot, (MessageType)type.SelectedItem!, locked ? message.Name : name?.Text ?? message.Name, locked || !InspectorPresenter.HasArguments(message.Type) ? message.Arguments : args.Select(a => a.Text).ToList(), variable?.Text ?? message.ResultVariable);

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
            var list = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Margin = Padding.Empty };
            card.Controls.Add(list);

            void AddArgument(string value)
            {
                var box = Box($"{slot.Slot}.arg{args.Count}", value, width, locked);
                args.Add(box);
                list.Controls.Add(box);
                box.TextChanged += (_, _) =>
                {
                    if (box == args[^1] && box.TextLength > 0) AddArgument("");
                };
                Bind([box], Apply);
            }

            foreach (var a in data.Arguments) AddArgument(a);
            if (!locked) AddArgument("");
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
    private void Bind(IReadOnlyList<TextBox> boxes, Action apply)
    {
        bool dirty = false;
        void Commit()
        {
            if (!dirty || _building) return;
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

    protected override void Dispose(bool disposing)
    {
        if (disposing) _timer.Dispose();
        base.Dispose(disposing);
    }
}