namespace SequenceBlocker.App.Interfaces;

public sealed record NewDiagramRequest(string Name, int Width, int Height, string Description = "");

public enum UnsavedChangesChoice { Save, Discard, Cancel }

public interface IDialogs
{
    NewDiagramRequest? AskNewDiagram();
    string? AskOpenPath();
    string? AskSavePath(string suggestedFileName);
    UnsavedChangesChoice AskSaveChanges(string documentName);
    void ShowError(string message);
}