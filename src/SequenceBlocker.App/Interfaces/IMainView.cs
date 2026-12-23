using SequenceBlocker.Core.Model;

namespace SequenceBlocker.App.Interfaces;

public interface IMainView
{
    void SetDiagram(Diagram diagram);
    void RefreshDiagram();
    void SetTitle(string title);
    void SetCommandsEnabled(bool hasDiagram);
}