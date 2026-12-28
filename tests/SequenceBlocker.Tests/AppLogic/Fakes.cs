using SequenceBlocker.App.Interfaces;
using SequenceBlocker.Core.Model;

namespace SequenceBlocker.Tests.AppLogic;

internal sealed class FakeView : IMainView
{
    public Diagram? Diagram { get; private set; }
    public int SetDiagramCalls { get; private set; }
    public int RefreshCalls { get; private set; }
    public string Title { get; private set; } = "";
    public bool CommandsEnabled { get; private set; }

    public void SetDiagram(Diagram diagram) { Diagram = diagram; SetDiagramCalls++; }
    public void RefreshDiagram() => RefreshCalls++;
    public void SetTitle(string title) => Title = title;
    public void SetCommandsEnabled(bool hasDiagram) => CommandsEnabled = hasDiagram;
    public void RestoreDiagram(Diagram previous, Diagram current) => Diagram = current;
    public void SetHistoryState(bool canUndo, bool canRedo) { }
}

internal sealed class FakeDialogs : IDialogs
{
    public NewDiagramRequest? NewRequest { get; set; }
    public string? OpenPath { get; set; }
    public string? SavePath { get; set; }
    public UnsavedChangesChoice Choice { get; set; } = UnsavedChangesChoice.Cancel;

    public List<string> Errors { get; } = [];
    public int NewAsked { get; private set; }
    public int OpenAsked { get; private set; }
    public int SaveAsked { get; private set; }
    public int UnsavedAsked { get; private set; }
    public string? LastSuggestedName { get; private set; }

    public NewDiagramRequest? AskNewDiagram() { NewAsked++; return NewRequest; }
    public string? AskOpenPath() { OpenAsked++; return OpenPath; }

    public string? AskSavePath(string suggestedFileName)
    {
        SaveAsked++;
        LastSuggestedName = suggestedFileName;
        return SavePath;
    }

    public UnsavedChangesChoice AskSaveChanges(string documentName) { UnsavedAsked++; return Choice; }
    public void ShowError(string message) => Errors.Add(message);
}