using System.Globalization;
using Alghoritm_lab5.Core.Algorithms;
using Alghoritm_lab5.Core.Models;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Styling;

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
    private const double AddEdgeOffset = 11;
    private const double EdgeLabelOffset = 15;
    private const double MinViewScale = 0.05;
    private const double MaxViewScale = 4.0;

    private double _scale = 1;
    private Vector _offset;

    private static readonly Typeface TextTypeface = new("Inter");
    private static readonly Typeface BoldTypeface = new("Inter", FontStyle.Normal, FontWeight.SemiBold);
    private static readonly Typeface MonoTypeface = new("Cascadia Mono,Consolas,Menlo,monospace");

    private IBrush CanvasBrush = new SolidColorBrush(Color.Parse("#0E141D"));
    private IBrush GridBrush = new SolidColorBrush(Color.Parse("#1B2534"));
    private IBrush NodeFillBrush = new SolidColorBrush(Color.Parse("#182233"));
    private IBrush NodeBorderBrush = new SolidColorBrush(Color.Parse("#3B4A63"));
    private IBrush NodeTextBrush = new SolidColorBrush(Color.Parse("#E9EEF7"));
    private IBrush MutedBrush = new SolidColorBrush(Color.Parse("#8E9AAF"));
    private IBrush AccentBrush = new SolidColorBrush(Color.Parse("#4F9CF9"));
    private IBrush AccentFillBrush = new SolidColorBrush(Color.Parse("#1B2C47"));
    private IBrush SuccessBrush = new SolidColorBrush(Color.Parse("#55D187"));
    private IBrush SuccessFillBrush = new SolidColorBrush(Color.Parse("#163126"));
    private IBrush WarningBrush = new SolidColorBrush(Color.Parse("#F2B84B"));
    private IBrush WarningFillBrush = new SolidColorBrush(Color.Parse("#352914"));
    private IBrush ErrorBrush = new SolidColorBrush(Color.Parse("#F06A6A"));
    private IBrush ErrorFillBrush = new SolidColorBrush(Color.Parse("#3A1D22"));
    private IBrush EdgeBrush = new SolidColorBrush(Color.Parse("#5B6B84"));
    private IBrush EdgeDimBrush = new SolidColorBrush(Color.Parse("#2A3444"));
    private IBrush PillBrush = new SolidColorBrush(Color.Parse("#F21A2331"));
    private IBrush PillBorderBrush = new SolidColorBrush(Color.Parse("#6B7C99"));
    private IBrush SelectedRingBrush = new SolidColorBrush(Color.Parse("#9DC7FF"));
    private ThemeVariant? _paletteTheme;

    private GraphDocument? _attachedDocument;
    private GraphNode? _dragNode;
    private Vector _dragOffset;
    private Guid? _pendingEdgeSourceId;
    private Point _pointerPosition;
    private Rect _contentBounds = new(0, 0, WorldWidth, WorldHeight);
    private bool _contentBoundsValid;
    private bool _autoFit = true;
    private Size _lastViewportSize;
    private bool _isPanning;
    private Point _panStartPoint;
    private Vector _panStartOffset;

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
        ActualThemeVariantChanged += (_, _) => InvalidateVisual();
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

        EnsurePalette();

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
        DrawGrid(context, VisibleWorldRect());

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

    /// <summary>
    /// Кисти холста берутся из активной темы приложения, чтобы граф корректно
    /// выглядел и в тёмной, и в светлой теме.
    /// </summary>
    private void EnsurePalette()
    {
        var theme = ActualThemeVariant;
        if (_paletteTheme == theme)
        {
            return;
        }

        _paletteTheme = theme;
        CanvasBrush = GetBrush("AppCanvasBrush", "#0E141D");
        GridBrush = GetBrush("AppGridBrush", "#1B2534");
        NodeFillBrush = GetBrush("AppNodeBrush", "#182233");
        NodeBorderBrush = GetBrush("AppNodeBorderBrush", "#3B4A63");
        NodeTextBrush = GetBrush("AppTextBrush", "#E9EEF7");
        MutedBrush = GetBrush("AppMutedBrush", "#8E9AAF");
        AccentBrush = GetBrush("AppAccentBrush", "#4F9CF9");
        AccentFillBrush = GetBrush("AppAccentSoftBrush", "#1B2C47");
        SuccessBrush = GetBrush("AppGoodBrush", "#55D187");
        SuccessFillBrush = GetBrush("AppGoodSoftBrush", "#163126");
        WarningBrush = GetBrush("AppWarnBrush", "#F2B84B");
        WarningFillBrush = GetBrush("AppWarnSoftBrush", "#352914");
        ErrorBrush = GetBrush("AppBadBrush", "#F06A6A");
        ErrorFillBrush = GetBrush("AppBadSoftBrush", "#3A1D22");
        EdgeBrush = GetBrush("AppEdgeBrush", "#5B6B84");
        EdgeDimBrush = GetBrush("AppEdgeDimBrush", "#2A3444");
        PillBrush = GetBrush("AppPillBrush", "#F21A2331");
        PillBorderBrush = GetBrush("AppPillBorderBrush", "#6B7C99");
        SelectedRingBrush = GetBrush("AppSelectedRingBrush", "#9DC7FF");
    }

    private IBrush GetBrush(string key, string fallback) =>
        this.TryFindResource(key, ActualThemeVariant, out var value) && value is IBrush brush
            ? brush
            : new SolidColorBrush(Color.Parse(fallback));

    private void UpdateTransform()
    {
        if (Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            _scale = 1;
            _offset = default;
            return;
        }

        if (!_autoFit)
        {
            if (_lastViewportSize.Width > 0 && _lastViewportSize.Height > 0)
            {
                _offset += new Vector(
                    (Bounds.Width - _lastViewportSize.Width) / 2,
                    (Bounds.Height - _lastViewportSize.Height) / 2);
            }

            _lastViewportSize = Bounds.Size;
            return;
        }

        if (!_contentBoundsValid)
        {
            _contentBounds = ComputeContentBounds();
            _contentBoundsValid = true;
        }

        var content = _contentBounds;
        _scale = Math.Min(Bounds.Width / content.Width, Bounds.Height / content.Height);
        _scale = Math.Clamp(_scale, 0.05, 1.25);
        _offset = new Vector(
            ((Bounds.Width - (content.Width * _scale)) / 2) - (content.X * _scale),
            ((Bounds.Height - (content.Height * _scale)) / 2) - (content.Y * _scale));
        _lastViewportSize = Bounds.Size;
    }

    /// <summary>Сбросить ручной масштаб и вернуть граф в видимую область.</summary>
    public void ResetView()
    {
        _autoFit = true;
        _contentBoundsValid = false;
        InvalidateVisual();
    }

    private void ZoomAt(Point position, double factor)
    {
        if (Bounds.Width <= 0 || Bounds.Height <= 0 || factor <= 0 || double.IsNaN(factor))
        {
            return;
        }

        if (_autoFit)
        {
            UpdateTransform();
        }

        var world = ToWorld(position);
        var nextScale = Math.Clamp(_scale * factor, MinViewScale, MaxViewScale);
        if (Math.Abs(nextScale - _scale) < 1e-9)
        {
            return;
        }

        _scale = nextScale;
        _offset = new Vector(
            position.X - (world.X * _scale),
            position.Y - (world.Y * _scale));
        _autoFit = false;
        _lastViewportSize = Bounds.Size;
        InvalidateVisual();
    }

    private void BeginPan(Point position, PointerEventArgs e)
    {
        Focus();
        _isPanning = true;
        _panStartPoint = position;
        _panStartOffset = _offset;
        Cursor = new Cursor(StandardCursorType.SizeAll);
        e.Pointer.Capture(this);
    }

    /// <summary>
    /// Границы изображения подгоняются под вершины, чтобы граф занимал
    /// максимум площади холста, а не фиксированные 1000×620.
    /// </summary>
    private Rect ComputeContentBounds()
    {
        var document = Document;
        if (document is null || document.Nodes.Count == 0)
        {
            return new Rect(0, 0, WorldWidth, WorldHeight);
        }

        var minX = double.MaxValue;
        var minY = double.MaxValue;
        var maxX = double.MinValue;
        var maxY = double.MinValue;

        foreach (var node in document.Nodes)
        {
            minX = Math.Min(minX, node.X);
            minY = Math.Min(minY, node.Y);
            maxX = Math.Max(maxX, node.X);
            maxY = Math.Max(maxY, node.Y);
        }

        const double pad = 56;
        var width = Math.Max(maxX - minX, 240) + (pad * 2);
        var height = Math.Max(maxY - minY, 180) + (pad * 2);
        var centerX = (minX + maxX) / 2;
        var centerY = (minY + maxY) / 2;

        return new Rect(centerX - (width / 2), centerY - (height / 2), width, height);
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
        var startX = Math.Floor(bounds.X / step) * step;
        var startY = Math.Floor(bounds.Y / step) * step;

        for (var x = startX; x <= bounds.Right; x += step)
        {
            context.DrawLine(pen, new Point(x, bounds.Y), new Point(x, bounds.Bottom));
        }

        for (var y = startY; y <= bounds.Bottom; y += step)
        {
            context.DrawLine(pen, new Point(bounds.X, y), new Point(bounds.Right, y));
        }
    }

    /// <summary>Видимая часть мировых координат с учётом текущего масштаба.</summary>
    private Rect VisibleWorldRect() =>
        new(
            ToWorld(new Point(0, 0)),
            ToWorld(new Point(Bounds.Width, Bounds.Height)));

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
            var isStepLabel = step?.EdgeLabels.ContainsKey(edge.Id) == true;
            DrawPill(
                context,
                label,
                labelCenter,
                selected ? AccentBrush : dimmed ? MutedBrush : NodeTextBrush,
                selected ? AccentBrush : dimmed ? EdgeBrush : PillBorderBrush,
                isStepLabel ? MonoTypeface : BoldTypeface,
                fontSize: 12);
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
        var fontScale = scale;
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

        context.DrawRectangle(PillBrush, new Pen(borderBrush, 1.2 * scale), rect, 4 * scale, 4 * scale);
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
            Math.Clamp(((fromCenter.X + toCenter.X) / 2) + shift.X + (perpendicular.X * EdgeLabelOffset * scale), 12, WorldWidth - 12),
            Math.Clamp(((fromCenter.Y + toCenter.Y) / 2) + shift.Y + (perpendicular.Y * EdgeLabelOffset * scale), 12, WorldHeight - 12));

        return true;
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        if (Document is null)
        {
            return;
        }

        var pointer = e.GetCurrentPoint(this);
        var updateKind = pointer.Properties.PointerUpdateKind;

        if (updateKind is PointerUpdateKind.MiddleButtonPressed or PointerUpdateKind.RightButtonPressed)
        {
            BeginPan(e.GetPosition(this), e);
            e.Handled = true;
            return;
        }

        if (updateKind != PointerUpdateKind.LeftButtonPressed)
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
                    BeginPan(e.GetPosition(this), e);
                }

                e.Handled = true;
                break;
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);

        if (_isPanning)
        {
            var current = e.GetPosition(this);
            _offset = _panStartOffset + (current - _panStartPoint);
            _autoFit = false;
            _lastViewportSize = Bounds.Size;
            InvalidateVisual();
            return;
        }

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

        if (_isPanning)
        {
            _isPanning = false;
            e.Pointer.Capture(null);
            Cursor = new Cursor(StandardCursorType.Arrow);
            InvalidateVisual();
            return;
        }

        if (_dragNode is not null)
        {
            _dragNode = null;
            e.Pointer.Capture(null);
            _contentBoundsValid = false;
            InvalidateVisual();
        }
    }

    protected override void OnPointerWheelChanged(PointerWheelEventArgs e)
    {
        base.OnPointerWheelChanged(e);

        if (Document is null || Math.Abs(e.Delta.Y) < 0.001)
        {
            return;
        }

        var factor = Math.Pow(1.15, Math.Sign(e.Delta.Y));
        ZoomAt(e.GetPosition(this), factor);
        e.Handled = true;
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);

        if (_isPanning)
        {
            _isPanning = false;
            Cursor = new Cursor(StandardCursorType.Arrow);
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
        else if (e.Key is Key.D0 or Key.NumPad0)
        {
            ResetView();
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
        _contentBoundsValid = false;
        _autoFit = true;
        _isPanning = false;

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
        if (e.Kind == GraphChangeKind.Structure)
        {
            _contentBoundsValid = false;
        }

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
