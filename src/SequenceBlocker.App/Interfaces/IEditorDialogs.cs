using SequenceBlocker.Core.Model.Blocks;

namespace SequenceBlocker.App.Interfaces;

public interface IEditorDialogs
{
    ObjectInfo? AskObjectInfo(string title, ObjectInfo? initial);
    bool Confirm(string message);
}