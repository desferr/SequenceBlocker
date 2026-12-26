using SequenceBlocker.Core.Model.Blocks;

namespace SequenceBlocker.App.Interfaces;

public interface IEditorDialogs
{
    bool Confirm(string message);
}