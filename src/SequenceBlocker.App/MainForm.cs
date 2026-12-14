using SequenceBlocker.Core.Model;

namespace SequenceBlocker.App;

public partial class MainForm : Form
{
    public MainForm()
    {
        InitializeComponent();
        Text = "SequenceBlocker";
        var check = Diagram.CreateEmpty("ref-check", 10, 10);
    }
}
