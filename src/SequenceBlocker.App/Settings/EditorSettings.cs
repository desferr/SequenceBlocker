using System.ComponentModel;

namespace SequenceBlocker.App.Settings;

public sealed class EditorSettings
{
    [Category("Canvas")] public float WheelZoomStep { get; set; } = 1.1f;
    [Category("Canvas")] public float ButtonZoomStep { get; set; } = 1.25f;
    [Category("Canvas")] public float MinZoom { get; set; } = 0.25f;
    [Category("Canvas")] public float MaxZoom { get; set; } = 4f;
    [Category("Canvas")] public float WheelScrollPixels { get; set; } = 60;
    [Category("Canvas")] public float FitMargin { get; set; } = 8;
    [Category("Canvas")] public int EdgeScrollZone { get; set; } = 30;
    [Category("Canvas")] public int EdgeScrollMaxDistance { get; set; } = 80;
    [Category("Canvas")] public float EdgeScrollSpeed { get; set; } = 0.6f;
    [Category("Canvas")] public int AutoScrollInterval { get; set; } = 30;
    [Category("Canvas")] public float ResizeHandleSize { get; set; } = 12;
    [Category("Canvas")] public float SelectedFrameWidth { get; set; } = 3;
    [Category("Canvas")] public Color WorkspaceColor { get; set; } = Color.FromArgb(232, 232, 232);
    [Category("Canvas")] public Color InvalidColor { get; set; } = Color.Firebrick;

    [Category("Window")] public int LeftPanelWidth { get; set; } = 230;
    [Category("Window")] public int RightPanelWidth { get; set; } = 300;
    [Category("Window")] public int MessageDurationMs { get; set; } = 5000;
    [Category("Window")] public Color ErrorColor { get; set; } = Color.Firebrick;
    [Category("Window")] public int HistoryDepth { get; set; } = 100;

    [Category("Properties panel")] public int RefreshDelayMs { get; set; } = 30;
    [Category("Properties panel")] public int CardBorderWidth { get; set; } = 2;
    [Category("Properties panel")] public int GroupLineWidth { get; set; } = 2;
    [Category("Properties panel")] public int ParameterLineWidth { get; set; } = 1;
    [Category("Properties panel")] public Color StrongLineColor { get; set; } = Color.FromArgb(90, 90, 90);
    [Category("Properties panel")] public Color WeakLineColor { get; set; } = Color.FromArgb(200, 200, 200);
    [Category("Properties panel")] public int SlotDiagramHeight { get; set; } = 160;
    [Category("Properties panel")] public int SlotDiagramHalfWidth { get; set; } = 18;

    [Category("New elements")] public string DiagramName { get; set; } = "Untitled";
    [Category("New elements")] public int DiagramWidth { get; set; } = 8;
    [Category("New elements")] public int DiagramHeight { get; set; } = 20;
    [Category("New elements")] public string ClassName { get; set; } = "Object";
    [Category("New elements")] public string MethodName { get; set; } = "method";
    [Category("New elements")] public string Condition { get; set; } = "condition";

    public void Normalize()
    {
        WheelZoomStep = Math.Clamp(WheelZoomStep, 1.01f, 3f);
        ButtonZoomStep = Math.Clamp(ButtonZoomStep, 1.01f, 3f);
        MinZoom = Math.Clamp(MinZoom, 0.05f, 1f);
        MaxZoom = Math.Clamp(MaxZoom, 1f, 16f);
        WheelScrollPixels = Math.Clamp(WheelScrollPixels, 1, 1000);
        FitMargin = Math.Clamp(FitMargin, 0, 200);
        EdgeScrollZone = Math.Clamp(EdgeScrollZone, 0, 200);
        EdgeScrollMaxDistance = Math.Clamp(EdgeScrollMaxDistance, 1, 1000);
        EdgeScrollSpeed = Math.Clamp(EdgeScrollSpeed, 0.05f, 10f);
        AutoScrollInterval = Math.Clamp(AutoScrollInterval, 10, 1000);
        ResizeHandleSize = Math.Clamp(ResizeHandleSize, 4, 60);
        SelectedFrameWidth = Math.Clamp(SelectedFrameWidth, 1, 20);
        LeftPanelWidth = Math.Clamp(LeftPanelWidth, 120, 1000);
        RightPanelWidth = Math.Clamp(RightPanelWidth, 160, 1000);
        MessageDurationMs = Math.Clamp(MessageDurationMs, 500, 60000);
        HistoryDepth = Math.Clamp(HistoryDepth, 1, 1000);
        RefreshDelayMs = Math.Clamp(RefreshDelayMs, 10, 1000);
        CardBorderWidth = Math.Clamp(CardBorderWidth, 1, 10);
        GroupLineWidth = Math.Clamp(GroupLineWidth, 1, 10);
        ParameterLineWidth = Math.Clamp(ParameterLineWidth, 1, 10);
        SlotDiagramHeight = Math.Clamp(SlotDiagramHeight, 100, 600);
        SlotDiagramHalfWidth = Math.Clamp(SlotDiagramHalfWidth, 5, 40);
        DiagramWidth = Math.Clamp(DiagramWidth, 1, 500);
        DiagramHeight = Math.Clamp(DiagramHeight, 1, 500);
        if (string.IsNullOrWhiteSpace(DiagramName)) DiagramName = "Untitled";
        if (string.IsNullOrWhiteSpace(ClassName)) ClassName = "Object";
        if (string.IsNullOrWhiteSpace(MethodName)) MethodName = "method";
        if (string.IsNullOrWhiteSpace(Condition)) Condition = "condition";
    }
}