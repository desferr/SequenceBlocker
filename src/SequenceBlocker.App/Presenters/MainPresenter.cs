using SequenceBlocker.App.Interfaces;
using SequenceBlocker.Core.Common;
using SequenceBlocker.Core.Model;
using SequenceBlocker.Core.Serialization;
using SequenceBlocker.Core.Services;

namespace SequenceBlocker.App.Presenters;

public sealed class MainPresenter
{
    public const string AppName = "SequenceBlocker";

    private readonly IMainView _view;
    private readonly IDialogs _dialogs;
    private DiagramEditor? _editor;

    private readonly Func<int>? _historyDepth;
    private DiagramHistory? _history;
    private string _saved = "";

    public MainPresenter(IMainView view, IDialogs dialogs, Func<int>? historyDepth = null)
    {
        _view = view ?? throw new ArgumentNullException(nameof(view));
        _dialogs = dialogs ?? throw new ArgumentNullException(nameof(dialogs));
        _historyDepth = historyDepth;
        UpdateView();
    }

    public DiagramEditor? Editor => _editor;

    public string? FilePath { get; private set; }
    public bool IsDirty => _history is not null && _history.Current != _saved;
    public bool CanUndo => _history?.CanUndo == true;
    public bool CanRedo => _history?.CanRedo == true;

    public string Title => _editor is null ? AppName : $"{(IsDirty ? "*" : "")}{DisplayName} - {AppName}";
    private string DisplayName => FilePath is not null ? Path.GetFileName(FilePath) : _editor?.Diagram.Name ?? "";

    public void NewDiagram()
    {
        if (!ConfirmCanClose()) return;

        var request = _dialogs.AskNewDiagram();
        if (request is null) return;

        Diagram diagram;
        try
        {
            diagram = Diagram.CreateEmpty(request.Name, request.Width, request.Height, request.Description);
        }
        catch (ArgumentException ex)
        {
            _dialogs.ShowError(ex.Message);
            return;
        }

        Attach(diagram, path: null);
    }

    public void Open()
    {
        if (!ConfirmCanClose()) return;

        var path = _dialogs.AskOpenPath();
        if (path is not null) LoadFrom(path);
    }
    public void OpenPath(string path)
    {
        if (ConfirmCanClose()) LoadFrom(path);
    }

    public bool Save()
    {
        if (_editor is null) return false;
        return FilePath is null ? SaveAs() : WriteTo(FilePath);
    }
    public bool SaveAs()
    {
        if (_editor is null) return false;

        var path = _dialogs.AskSavePath(SuggestedFileName());
        return path is not null && WriteTo(path);
    }

    public bool ConfirmCanClose()
    {
        if (_editor is null || !IsDirty) return true;

        return _dialogs.AskSaveChanges(DisplayName) switch
        {
            UnsavedChangesChoice.Save => Save(),
            UnsavedChangesChoice.Discard => true,
            _ => false
        };
    }

    public void Undo()
    {
        if (CanUndo) Restore(_history!.Undo());
    }
    public void Redo()
    {
        if (CanRedo) Restore(_history!.Redo());
    }
    private void Restore(OperationResult<Diagram> result)
    {
        if (!result.IsSuccess)
        {
            _dialogs.ShowError(result.Error!);
            return;
        }

        var previous = _editor!.Diagram;
        Bind(result.Value);
        _view.RestoreDiagram(previous, result.Value);
        UpdateView();
    }

    private void Bind(Diagram diagram)
    {
        if (_editor is not null) _editor.Changed -= OnEditorChanged;
        _editor = new DiagramEditor(diagram);
        _editor.Changed += OnEditorChanged;
    }

    private void LoadFrom(string path)
    {
        OperationResult<Diagram> result;
        try
        {
            result = DiagramSerializer.Load(path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _dialogs.ShowError($"Cannot read \"{Path.GetFileName(path)}\": {ex.Message}");
            return;
        }

        if (!result.IsSuccess)
        {
            _dialogs.ShowError($"Cannot open \"{Path.GetFileName(path)}\": {result.Error}");
            return;
        }

        Attach(result.Value, path);
    }

    private bool WriteTo(string path)
    {
        try
        {
            DiagramSerializer.Save(_editor!.Diagram, path);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException)
        {
            _dialogs.ShowError($"Cannot save \"{Path.GetFileName(path)}\": {ex.Message}");
            return false;
        }

        FilePath = path;
        _saved = _history!.Current;
        UpdateView();
        return true;
    }

    private void Attach(Diagram diagram, string? path)
    {
        Bind(diagram);
        _history = new DiagramHistory(diagram, _historyDepth);
        _saved = _history.Current;
        FilePath = path;

        _view.SetDiagram(diagram);
        UpdateView();
    }
    private void OnEditorChanged(object? sender, EventArgs e)
    {
        _history!.Record(_editor!.Diagram);
        _view.RefreshDiagram();
        UpdateView();
    }

    private void UpdateView()
    {
        _view.SetTitle(Title);
        _view.SetCommandsEnabled(_editor is not null);
        _view.SetHistoryState(CanUndo, CanRedo);
    }

    private string SuggestedFileName()
    {
        if (FilePath is not null) return Path.GetFileName(FilePath);

        var invalid = Path.GetInvalidFileNameChars();
        var safe = string.Concat(_editor!.Diagram.Name.Select(c => invalid.Contains(c) ? '_' : c));
        return safe + DiagramSerializer.FileExtension; 
    }
}