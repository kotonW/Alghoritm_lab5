using System.Globalization;
using Alghoritm_lab5.Core.Algorithms;
using Alghoritm_lab5.Core.Models;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;

namespace Alghoritm_lab5.App.Controls;

/// <summary>
/// Интерактивный холст графа: отрисовка вершин и рёбер, выбор, перетаскивание,
/// добавление вершин и рёбер, подсветка шагов алгоритма.
/// </summary>
public sealed class GraphCanvas : Control
{
    public const double NodeRadius = 24;
    public const double WorldWidth = 1000;
    public const double WorldHeight = 620;
    private const double MinScreenNodeRadius = 9.5;
    private const double AddEdgeOffset = 9;

    private double _scale = 1;
    private Vector _offset;

    private static readonly Typeface TextTypeface = new("Inter");
    private static readonly Typeface BoldTypeface = new("Inter", FontStyle.Normal, FontWeight.SemiBold);
    private static readonly Typeface MonoTypeface = new("Cascadia Mono,Consolas,Menlo,monospace");

    private static readonly IBrush CanvasBrush = new SolidColorBrush(Color.Parse("#0E141D"));
    private static readonly IBrush GridBrush = new SolidColorBrush(Color.Parse("#1B2534"));
    private static readonly IBrush NodeFillBrush = new SolidColorBrush(Color.Parse("#182233"));
    private static readonly IBrush NodeBorderBrush = new SolidColorBrush(Color.Parse("#3B4A63"));
    private static readonly IBrush NodeTextBrush = new SolidColorBrush(Color.Parse("#E9EEF7"));
    private static readonly IBrush MutedBrush = new SolidColorBrush(Color.Parse("#8E9AAF"));
    private static readonly IBrush AccentBrush = new SolidColorBrush(Color.Parse("#4F9CF9"));
    private static readonly IBrush AccentFillBrush = new SolidColorBrush(Color.Parse("#1B2C47"));
    private static readonly IBrush SuccessBrush = new SolidColorBrush(Color.Parse("#55D187"));
    private static readonly IBrush SuccessFillBrush = new SolidColorBrush(Color.Parse("#163126"));
    private static readonly IBrush WarningBrush = new SolidColorBrush(Color.Parse("#F2B84B"));
    private static readonly IBrush WarningFillBrush = new SolidColorBrush(Color.Parse("#352914"));
    private static readonly IBrush ErrorBrush = new SolidColorBrush(Color.Parse("#F06A6A"));
    private static readonly IBrush ErrorFillBrush = new SolidColorBrush(Color.Parse("#3A1D22"));
    private static readonly IBrush EdgeBrush = new SolidColorBrush(Color.Parse("#5B6B84"));
    private static readonly IBrush EdgeDimBrush = new SolidColorBrush(Color.Parse("#2A3444"));
    private static readonly IBrush PillBrush = new SolidColorBrush(Color.Parse("#F0141A23"));
    private static readonly IBrush PillBorderBrush = new SolidColorBrush(Color.Parse("#3B4A63"));
    private static readonly IBrush SelectedRingBrush = new SolidColorBrush(Color.Parse("#9DC7FF"));

    private GraphDocument? _attachedDocument;
    private GraphNode? _dragNode;
    private Vector _dragOffset;
    private Guid? _pendingEdgeSourceId;
    private Point _pointerPosition;

    static GraphCanvas()
    {
        AffectsRender<GraphCanvas>(
            DocumentProperty,
            StepProperty,
            SelectedNodeIdProperty,
            SelectedEdgeIdProperty,
            ModeProperty);
    }

    public GraphCanvas()
    {
        Focusable = true;
        ClipToBounds = true;
        Cursor = new Cursor(StandardCursorType.Arrow);
    }

    public static readonly StyledProperty<GraphDocument?> DocumentProperty =
        AvaloniaProperty.Register<GraphCanvas, GraphDocument?>(nameof(Document));

    public static readonly StyledProperty<AlgorithmStep?> StepProperty =
        AvaloniaProperty.Register<GraphCanvas, AlgorithmStep?>(nameof(Step));

    public static readonly StyledProperty<GraphEditorMode> ModeProperty =
        AvaloniaProperty.Register<GraphCanvas, GraphEditorMode>(nameof(Mode));

    public static readonly StyledProperty<Guid?> SelectedNodeIdProperty =
        AvaloniaProperty.Register<GraphCanvas, Guid?>(
            nameof(SelectedNodeId),
            defaultBindingMode: BindingMode.TwoWay);

    public static readonly StyledProperty<Guid?> SelectedEdgeIdProperty =
        AvaloniaProperty.Register<GraphCanvas, Guid?>(
            nameof(SelectedEdgeId),
            defaultBindingMode: BindingMode.TwoWay);

    public GraphDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    public AlgorithmStep? Step
    {
        get => GetValue(StepProperty);
        set => SetValue(StepProperty, value);
    }

    public GraphEditorMode Mode
    {
        get => GetValue(ModeProperty);
        set => SetValue(ModeProperty, value);
    }

    public Guid? SelectedNodeId
    {
        get => GetValue(SelectedNodeIdProperty);
        set => SetValue(SelectedNodeIdProperty, value);
    }

    public Guid? SelectedEdgeId
    {
        get => GetValue(SelectedEdgeIdProperty);
        set => SetValue(SelectedEdgeIdProperty, value);
    }

    public void DeleteSelection()
    {
        if (Document is null)
        {
            return;
        }

        if (SelectedNodeId is Guid nodeId)
        {
            Document.RemoveNode(nodeId);
            SetCurrentValue(SelectedNodeIdProperty, null);
        }
        else if (SelectedEdgeId is Guid edgeId)
        {
            Document.RemoveEdge(edgeId);
            SetCurrentValue(SelectedEdgeIdProperty, null);
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == DocumentProperty)
        {
            AttachDocument(change.GetNewValue<GraphDocument?>());
        }
        else if (change.Property == ModeProperty && Mode != GraphEditorMode.AddEdge)
        {
            _pendingEdgeSourceId = null;
        }
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var bounds = new Rect(Bounds.Size);
        context.FillRectangle(CanvasBrush, bounds);

        var document = Document;
        if (document is null || document.Nodes.Count == 0)
        {
            DrawCenteredText(
                context,
                "Включите режим «Вершина» и щёлкните по полю, чтобы добавить первую вершину",
                bounds.Center,
                13,
                MutedBrush);
            return;
        }

        UpdateTransform();
        using var transform = context.PushTransform(
            Matrix.CreateScale(_scale, _scale) *
            Matrix.CreateTranslation(_offset.X, _offset.Y));

        context.FillRectangle(CanvasBrush, new Rect(0, 0, WorldWidth, WorldHeight));
        DrawGrid(context, new Rect(0, 0, WorldWidth, WorldHeight));

        var step = Step;
        var nodeMap = document.Nodes.ToDictionary(node => node.Id);
        var dimEdges = step?.DimOthers == true && step.EdgeLabels.Count == 0;

        foreach (var edge in document.Edges)
        {
            if (!nodeMap.TryGetValue(edge.FromId, out var from) ||
                !nodeMap.TryGetValue(edge.ToId, out var to))
            {
                continue;
            }

            DrawEdge(context, document, step, edge, from, to, dimEdges);
        }

        if (_pendingEdgeSourceId is Guid pendingId && nodeMap.TryGetValue(pendingId, out var pendingNode))
        {
            var pendingPen = new Pen(AccentBrush, 2 * VisualScale, new DashStyle([6 * VisualScale, 4 * VisualScale], 0));
            context.DrawLine(pendingPen, new Point(pendingNode.X, pendingNode.Y), _pointerPosition);
            context.DrawEllipse(
                null,
                new Pen(AccentBrush, 3 * VisualScale),
                new Point(pendingNode.X, pendingNode.Y),
                NodeDrawRadius + (5 * VisualScale),
                NodeDrawRadius + (5 * VisualScale));
        }

        foreach (var node in document.Nodes)
        {
            DrawNode(context, document, step, node);
        }
    }

    protected override Size MeasureOverride(Size availableSize) =>
        new(
            double.IsInfinity(availableSize.Width) ? WorldWidth : availableSize.Width,
            double.IsInfinity(availableSize.Height) ? WorldHeight : availableSize.Height);

    private void UpdateTransform()
    {
        if (Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            _scale = 1;
            _offset = default;
            return;
        }

        _scale = Math.Min(Bounds.Width / WorldWidth, Bounds.Height / WorldHeight);
        _scale = Math.Max(0.05, _scale);
        _offset = new Vector(
            (Bounds.Width - (WorldWidth * _scale)) / 2,
            (Bounds.Height - (WorldHeight * _scale)) / 2);
    }

    private Point ToWorld(Point position) =>
        new(
            (position.X - _offset.X) / _scale,
            (position.Y - _offset.Y) / _scale);

    /// <summary>
    /// Минимальный экранный размер вершины: при сильном уменьшении холста
    /// вершины и подписи не становятся микроскопическими.
    /// </summary>
    private double NodeDrawRadius => Math.Max(NodeRadius, MinScreenNodeRadius / Math.Max(_scale, 0.001));

    /// <summary>
    /// Компенсация масштаба для толщин линий, шрифтов и отступов,
    /// чтобы на экране они сохраняли читаемый размер.
    /// </summary>
    private double VisualScale => Math.Max(1d, 1d / Math.Max(_scale, 0.001));

    private void DrawGrid(DrawingContext context, Rect bounds)
    {
        const double step = 28;
        var pen = new Pen(GridBrush, 0.9 * VisualScale);

        for (var x = step; x < bounds.Width; x += step)
        {
            context.DrawLine(pen, new Point(x, 0), new Point(x, bounds.Height));
        }

        for (var y = step; y < bounds.Height; y += step)
        {
            context.DrawLine(pen, new Point(0, y), new Point(bounds.Width, y));
        }
    }

    private void DrawEdge(
        DrawingContext context,
        GraphDocument document,
        AlgorithmStep? step,
        GraphEdge edge,
        GraphNode from,
        GraphNode to,
        bool dimEdges)
    {
        if (!TryGetEdgeGeometry(document, edge, from, to, out var start, out var end, out var arrowTip, out var labelCenter))
        {
            return;
        }

        var selected = SelectedEdgeId == edge.Id;
        var warning = step?.WarningEdges.Contains(edge.Id) == true;
        var accent = step?.AccentEdges.Contains(edge.Id) == true;
        var success = step?.SuccessEdges.Contains(edge.Id) == true;
        var dimmed = dimEdges && !warning && !accent && !success;

        var brush = selected
            ? AccentBrush
            : warning
                ? ErrorBrush
                : accent
                    ? AccentBrush
                    : success
                        ? SuccessBrush
                        : dimmed
                            ? EdgeDimBrush
                            : EdgeBrush;

        var thickness = (selected ? 3.6 : accent || warning ? 2.8 : 2.0) * VisualScale;
        var pen = new Pen(brush, thickness);
        context.DrawLine(pen, start, end);

        if (document.IsDirected)
        {
            DrawArrowHead(context, brush, end, arrowTip, VisualScale);
        }

        string? label = null;
        if (step?.EdgeLabels.TryGetValue(edge.Id, out var stepLabel) == true)
        {
            label = stepLabel;
        }
        else if (edge.Weight > 0)
        {
            label = edge.Weight.ToString("0.###", CultureInfo.InvariantCulture);
        }

        if (!string.IsNullOrEmpty(label))
        {
            DrawPill(
                context,
                label,
                labelCenter,
                selected ? AccentBrush : dimmed ? EdgeDimBrush : MutedBrush,
                dimmed ? EdgeDimBrush : PillBorderBrush,
                edge.Weight > 0 ? (step?.EdgeLabels.ContainsKey(edge.Id) == true ? MonoTypeface : TextTypeface) : TextTypeface);
        }
    }

    private void DrawNode(
        DrawingContext context,
        GraphDocument document,
        AlgorithmStep? step,
        GraphNode node)
    {
        var center = new Point(node.X, node.Y);
        var selected = SelectedNodeId == node.Id;
        var warning = step?.WarningNodes.Contains(node.Id) == true;
        var accent = step?.AccentNodes.Contains(node.Id) == true;
        var success = step?.SuccessNodes.Contains(node.Id) == true;
        var dimmed = step?.DimOthers == true && !warning && !accent && !success;

        var fill = warning
            ? ErrorFillBrush
            : accent
                ? AccentFillBrush
                : success
                    ? SuccessFillBrush
                    : dimmed
                        ? NodeFillBrush
                        : NodeFillBrush;
        var border = warning
            ? ErrorBrush
            : accent
                ? AccentBrush
                : success
                    ? SuccessBrush
                    : dimmed
                        ? EdgeDimBrush
                        : NodeBorderBrush;
        var textBrush = dimmed ? MutedBrush : NodeTextBrush;
        var radius = NodeDrawRadius;

        context.DrawEllipse(fill, new Pen(border, (selected ? 3.2 : 1.8) * VisualScale), center, radius, radius);

        if (selected)
        {
            var ringRadius = radius + (5 * VisualScale);
            context.DrawEllipse(null, new Pen(SelectedRingBrush, 1.3 * VisualScale), center, ringRadius, ringRadius);
        }

        var fontSize = Math.Min(
            (node.Name.Length <= 3 ? 13.5 : 10.5) * VisualScale,
            radius * (node.Name.Length <= 3 ? 0.85 : 0.65));
        DrawCenteredText(context, node.Name, center, fontSize, textBrush, bold: true);

        if (step?.NodeLabels.TryGetValue(node.Id, out var badge) == true && !string.IsNullOrWhiteSpace(badge))
        {
            DrawPill(
                context,
                badge,
                new Point(center.X, center.Y + radius + (8 * VisualScale)),
                dimmed ? MutedBrush : NodeTextBrush,
                dimmed ? EdgeDimBrush : border,
                MonoTypeface,
                fontSize: 10.5);
        }
    }

    private static void DrawArrowHead(DrawingContext context, IBrush brush, Point lineEnd, Point tip, double scale)
    {
        var direction = new Vector(tip.X - lineEnd.X, tip.Y - lineEnd.Y);
        if (direction.Length < 0.01)
        {
            return;
        }

        direction = direction / direction.Length;
        var perpendicular = new Vector(-direction.Y, direction.X);
        var basePoint = tip - direction * (11 * scale);
        var left = basePoint + perpendicular * (6 * scale);
        var right = basePoint - perpendicular * (6 * scale);

        var geometry = new StreamGeometry();
        using (var geometryContext = geometry.Open())
        {
            geometryContext.BeginFigure(tip, true);
            geometryContext.LineTo(left);
            geometryContext.LineTo(right);
            geometryContext.EndFigure(true);
        }

        context.DrawGeometry(brush, null, geometry);
    }

    private void DrawPill(
        DrawingContext context,
        string text,
        Point center,
        IBrush textBrush,
        IBrush borderBrush,
        Typeface typeface,
        double fontSize = 11)
    {
        var scale = VisualScale;
        var fontScale = Math.Min(scale, 0.9);
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            typeface,
            fontSize * fontScale,
            textBrush);

        var paddingX = 3 * scale;
        var paddingY = 1.5 * scale;
        var rect = new Rect(
            center.X - (formatted.Width / 2) - paddingX,
            center.Y - (formatted.Height / 2) - paddingY,
            formatted.Width + (paddingX * 2),
            formatted.Height + (paddingY * 2));

        context.DrawRectangle(PillBrush, new Pen(borderBrush, Math.Min(scale, 1.2)), rect, 4 * scale, 4 * scale);
        context.DrawText(
            formatted,
            new Point(center.X - (formatted.Width / 2), center.Y - (formatted.Height / 2)));
    }

    private static void DrawCenteredText(
        DrawingContext context,
        string text,
        Point center,
        double fontSize,
        IBrush brush,
        bool bold = false)
    {
        var formatted = new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            bold ? BoldTypeface : TextTypeface,
            fontSize,
            brush);

        context.DrawText(
            formatted,
            new Point(center.X - (formatted.Width / 2), center.Y - (formatted.Height / 2)));
    }

    private bool TryGetEdgeGeometry(
        GraphDocument document,
        GraphEdge edge,
        GraphNode from,
        GraphNode to,
        out Point start,
        out Point end,
        out Point arrowTip,
        out Point labelCenter)
    {
        start = default;
        end = default;
        arrowTip = default;
        labelCenter = default;

        var radius = NodeDrawRadius;
        var scale = VisualScale;
        var fromCenter = new Point(from.X, from.Y);
        var toCenter = new Point(to.X, to.Y);
        var vector = new Vector(toCenter.X - fromCenter.X, toCenter.Y - fromCenter.Y);
        var length = vector.Length;
        if (length < (radius * 2) + 2)
        {
            return false;
        }

        var direction = vector / length;
        var perpendicular = new Vector(-direction.Y, direction.X);
        var offset = document.IsDirected && document.FindEdgeBetween(edge.ToId, edge.FromId) is not null
            ? AddEdgeOffset * scale
            : 0;
        var shift = perpendicular * offset;

        start = fromCenter + direction * radius + shift;
        arrowTip = toCenter - direction * (radius + (2 * scale)) + shift;
        end = arrowTip - direction * (9 * scale);
        labelCenter = new Point(
            ((fromCenter.X + toCenter.X) / 2) + shift.X,
            ((fromCenter.Y + toCenter.Y) / 2) + shift.Y);

        return true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (Document is null || e.GetCurrentPoint(this).Properties.PointerUpdateKind != PointerUpdateKind.LeftButtonPressed)
        {
            return;
        }

        Focus();
        var position = ToWorld(e.GetPosition(this));
        _pointerPosition = position;
        var node = HitTestNode(position);
        var edge = HitTestEdge(position);

        switch (Mode)
        {
            case GraphEditorMode.AddNode:
                if (node is null)
                {
                    var added = Document.AddNode(null, Math.Clamp(position.X, NodeDrawRadius, WorldWidth - NodeDrawRadius), Math.Clamp(position.Y, NodeDrawRadius, WorldHeight - NodeDrawRadius));
                    SelectNode(added.Id);
                    InvalidateVisual();
                }
                else
                {
                    SelectNode(node.Id);
                }

                e.Handled = true;
                break;

            case GraphEditorMode.AddEdge:
                if (node is null)
                {
                    _pendingEdgeSourceId = null;
                    SetCurrentValue(SelectedEdgeIdProperty, null);
                    InvalidateVisual();
                    e.Handled = true;
                    return;
                }

                if (_pendingEdgeSourceId is null)
                {
                    _pendingEdgeSourceId = node.Id;
                    SelectNode(node.Id);
                }
                else if (_pendingEdgeSourceId == node.Id)
                {
                    _pendingEdgeSourceId = null;
                    InvalidateVisual();
                }
                else
                {
                    var source = _pendingEdgeSourceId.Value;
                    var created = Document.AddEdge(source, node.Id, 1);
                    _pendingEdgeSourceId = null;
                    if (created is not null)
                    {
                        SelectEdge(created.Id);
                    }

                    InvalidateVisual();
                }

                e.Handled = true;
                break;

            default:
                if (node is not null)
                {
                    SelectNode(node.Id);
                    _dragNode = node;
                    _dragOffset = new Vector(node.X - position.X, node.Y - position.Y);
                    e.Pointer.Capture(this);
                }
                else if (edge is not null)
                {
                    SelectEdge(edge.Id);
                }
                else
                {
                    SetCurrentValue(SelectedNodeIdProperty, null);
                    SetCurrentValue(SelectedEdgeIdProperty, null);
                }

                e.Handled = true;
                break;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        var position = ToWorld(e.GetPosition(this));
        _pointerPosition = position;

        if (_dragNode is not null &&
            e.GetCurrentPoint(this).Properties.IsLeftButtonPressed &&
            Document is not null)
        {
            _dragNode.X = Math.Clamp(position.X + _dragOffset.X, NodeDrawRadius, WorldWidth - NodeDrawRadius);
            _dragNode.Y = Math.Clamp(position.Y + _dragOffset.Y, NodeDrawRadius, WorldHeight - NodeDrawRadius);
            InvalidateVisual();
        }
        else if (_pendingEdgeSourceId is not null)
        {
            InvalidateVisual();
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (_dragNode is not null)
        {
            _dragNode = null;
            e.Pointer.Capture(null);
            InvalidateVisual();
        }
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);

        if (e.Key == Key.Delete)
        {
            DeleteSelection();
            e.Handled = true;
        }
        else if (e.Key == Key.Escape)
        {
            _pendingEdgeSourceId = null;
            SetCurrentValue(SelectedNodeIdProperty, null);
            SetCurrentValue(SelectedEdgeIdProperty, null);
            InvalidateVisual();
            e.Handled = true;
        }
    }

    private GraphNode? HitTestNode(Point position)
    {
        var document = Document;
        if (document is null)
        {
            return null;
        }

        for (var i = document.Nodes.Count - 1; i >= 0; i--)
        {
            var node = document.Nodes[i];
            var distance = Math.Sqrt(Math.Pow(node.X - position.X, 2) + Math.Pow(node.Y - position.Y, 2));
            if (distance <= NodeDrawRadius + (6 * VisualScale))
            {
                return node;
            }
        }

        return null;
    }

    private GraphEdge? HitTestEdge(Point position)
    {
        var document = Document;
        if (document is null)
        {
            return null;
        }

        for (var i = document.Edges.Count - 1; i >= 0; i--)
        {
            var edge = document.Edges[i];
            if (document.FindNode(edge.FromId) is not { } from ||
                document.FindNode(edge.ToId) is not { } to ||
                !TryGetEdgeGeometry(document, edge, from, to, out var start, out var end, out _, out var labelCenter))
            {
                continue;
            }

            if (DistanceToSegment(position, start, end) <= 9 * VisualScale ||
                Distance(position, labelCenter) <= 15 * VisualScale)
            {
                return edge;
            }
        }

        return null;
    }

    private static double Distance(Point left, Point right) =>
        Math.Sqrt(Math.Pow(left.X - right.X, 2) + Math.Pow(left.Y - right.Y, 2));

    private static double DistanceToSegment(Point point, Point start, Point end)
    {
        var segment = new Vector(end.X - start.X, end.Y - start.Y);
        var lengthSquared = (segment.X * segment.X) + (segment.Y * segment.Y);
        if (lengthSquared < 0.0001)
        {
            return Distance(point, start);
        }

        var pointVector = new Vector(point.X - start.X, point.Y - start.Y);
        var t = ((pointVector.X * segment.X) + (pointVector.Y * segment.Y)) / lengthSquared;
        t = Math.Clamp(t, 0, 1);
        var projection = start + segment * t;
        return Distance(point, projection);
    }

    private void SelectNode(Guid id)
    {
        SetCurrentValue(SelectedEdgeIdProperty, null);
        SetCurrentValue(SelectedNodeIdProperty, id);
    }

    private void SelectEdge(Guid id)
    {
        SetCurrentValue(SelectedNodeIdProperty, null);
        SetCurrentValue(SelectedEdgeIdProperty, id);
    }

    private void AttachDocument(GraphDocument? document)
    {
        if (_attachedDocument is not null)
        {
            _attachedDocument.Changed -= OnDocumentChanged;
        }

        _attachedDocument = document;

        if (_attachedDocument is not null)
        {
            _attachedDocument.Changed += OnDocumentChanged;
        }

        if (SelectedNodeId is Guid nodeId && document?.FindNode(nodeId) is null)
        {
            SetCurrentValue(SelectedNodeIdProperty, null);
        }

        if (SelectedEdgeId is Guid edgeId && document?.FindEdge(edgeId) is null)
        {
            SetCurrentValue(SelectedEdgeIdProperty, null);
        }

        if (_pendingEdgeSourceId is Guid pending && document?.FindNode(pending) is null)
        {
            _pendingEdgeSourceId = null;
        }

        InvalidateVisual();
    }

    private void OnDocumentChanged(object? sender, GraphChangedEventArgs e)
    {
        var document = Document;
        if (SelectedNodeId is Guid nodeId && document?.FindNode(nodeId) is null)
        {
            SetCurrentValue(SelectedNodeIdProperty, null);
        }

        if (SelectedEdgeId is Guid edgeId && document?.FindEdge(edgeId) is null)
        {
            SetCurrentValue(SelectedEdgeIdProperty, null);
        }

        if (_pendingEdgeSourceId is Guid pending && document?.FindNode(pending) is null)
        {
            _pendingEdgeSourceId = null;
        }

        InvalidateVisual();
    }
}
