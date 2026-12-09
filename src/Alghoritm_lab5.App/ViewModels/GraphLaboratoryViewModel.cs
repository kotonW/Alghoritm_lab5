using System.Collections.ObjectModel;
using System.Text;
using Alghoritm_lab5.App.Controls;
using Alghoritm_lab5.App.Services;
using Alghoritm_lab5.Core.Algorithms;
using Alghoritm_lab5.Core.Models;
using Alghoritm_lab5.Core.Samples;
using Alghoritm_lab5.Core.Serialization;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Alghoritm_lab5.App.ViewModels;

public enum LabTask
{
    Traversal,
    MaxFlow,
    Mst,
    ShortestPath,
}

public sealed partial class GraphLaboratoryViewModel : ObservableObject
{
    private readonly DispatcherTimer _timer;
    private GraphDocument _document = null!;
    private AlgorithmResult? _lastResult;

    public GraphLaboratoryViewModel(LabTask task)
    {
        Task = task;
        TabTitle = task switch
        {
            LabTask.Traversal => "1. Обход графа",
            LabTask.MaxFlow => "2. Максимальный поток",
            LabTask.Mst => "3. Остовное дерево",
            _ => "4. Кратчайший путь",
        };
        Title = task switch
        {
            LabTask.Traversal => "Обход взвешенного графа в ширину и в глубину",
            LabTask.MaxFlow => "Максимальный поток в транспортной сети",
            LabTask.Mst => "Минимальное остовное дерево",
            _ => "Кратчайший путь между двумя вершинами",
        };
        Description = task switch
        {
            LabTask.Traversal =>
                "Редактируйте граф на холсте, сохраняйте и загружайте его, смотрите матрицу смежности или инцидентности. " +
                "Затем запустите BFS или DFS и пройдите шаги обхода.",
            LabTask.MaxFlow =>
                "У каждого ребра есть пропускная способность - сколько по нему можно провести. " +
                "Алгоритм Форда-Фалкерсона по шагам находит максимальный поток из истока в сток " +
                "и показывает, где у сети самое узкое место.",
            LabTask.Mst =>
                "Постройте минимальное остовное дерево алгоритмом Краскала или Прима. Дерево можно сохранить в отдельный JSON-файл.",
            _ =>
                "Выберите начальную и конечную вершины и запустите алгоритм Дейкстры. " +
                "Каждый шаг показывает расстояния, релаксацию рёбер и итоговый маршрут.",
        };
        StatusMessage = "Загружен демонстрационный граф. Можно сразу запускать алгоритм или отредактировать граф.";

        TraversalOptions = ["Поиск в ширину (BFS)", "Поиск в глубину (DFS)"];
        MstOptions = ["Краскал", "Прим"];
        MatrixKindOptions = ["Смежности", "Инцидентности"];

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(PlaybackInterval),
        };
        _timer.Tick += (_, _) =>
        {
            if (CurrentStepIndex < Steps.Count - 1)
            {
                CurrentStepIndex++;
            }
            else
            {
                StopPlayback();
            }
        };

        SetDocument(CreateSample(task), preserveStatus: false);
    }

    public LabTask Task { get; }

    public string TabTitle { get; }

    public string Title { get; }

    public string Description { get; }

    public bool IsTraversal => Task == LabTask.Traversal;

    public bool IsMaxFlow => Task == LabTask.MaxFlow;

    public bool IsMst => Task == LabTask.Mst;

    public bool IsShortestPath => Task == LabTask.ShortestPath;

    public bool ShowTarget => IsMaxFlow || IsShortestPath;

    public string StartLabel => Task switch
    {
        LabTask.MaxFlow => "Исток",
        LabTask.Mst => "Стартовая вершина (для Прима)",
        LabTask.ShortestPath => "Начальная вершина",
        _ => "Стартовая вершина",
    };

    public string TargetLabel => IsMaxFlow ? "Сток" : "Конечная вершина";

    public string WeightLabel => IsMaxFlow ? "Пропускная способность" : "Вес ребра";

    public IReadOnlyList<string> TraversalOptions { get; }

    public IReadOnlyList<string> MstOptions { get; }

    public IReadOnlyList<string> MatrixKindOptions { get; }

    public ObservableCollection<AlgorithmStep> Steps { get; } = [];

    public FileDialogService FileService { get; } = new();

    public GraphDocument Document
    {
        get => _document;
        private set
        {
            if (ReferenceEquals(_document, value))
            {
                return;
            }

            if (_document is not null)
            {
                _document.Changed -= OnDocumentChanged;
            }

            _document = value;
            _document.Changed += OnDocumentChanged;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsDirected));
        }
    }

    public AlgorithmStep? CurrentStep =>
        CurrentStepIndex >= 0 && CurrentStepIndex < Steps.Count ? Steps[CurrentStepIndex] : null;

    public string CurrentStepTitle => CurrentStep?.Title ?? "Шаг не выбран";

    public string CurrentStepDescription =>
        CurrentStep?.Description ??
        $"{Description}\n\nНажмите «Выполнить алгоритм», затем «Далее» или «Пуск», чтобы просмотреть шаги.";

    public string StepPositionText => Steps.Count == 0
        ? "Шаги не построены"
        : $"Шаг {Math.Clamp(CurrentStepIndex + 1, 1, Steps.Count)} из {Steps.Count}";

    public bool CanGoPrevious => CurrentStepIndex > 0;

    public bool CanGoNext => CurrentStepIndex >= 0 && CurrentStepIndex < Steps.Count - 1;

    public bool HasSelection => SelectedNodeId is not null || SelectedEdgeId is not null;

    public bool HasSelectedNode => SelectedNode is not null;

    public bool HasSelectedEdge => SelectedEdge is not null;

    public bool HasMstResult => IsMst && _lastResult?.ResultEdges.Count > 0;

    public string PlayButtonText => IsPlaying ? "⏸ Пауза" : "▶ Пуск";

    public bool IsDirected
    {
        get => Document.IsDirected;
        set
        {
            if (Document.IsDirected == value)
            {
                return;
            }

            Document.IsDirected = value;
            OnPropertyChanged();
        }
    }

    public string SelectedNodeName
    {
        get => SelectedNode?.Name ?? string.Empty;
        set
        {
            if (SelectedNode is null || SelectedNode.Name == value)
            {
                return;
            }

            SelectedNode.Name = value;
            OnPropertyChanged();
        }
    }

    public decimal? SelectedEdgeWeight
    {
        get => SelectedEdge is null ? null : (decimal)SelectedEdge.Weight;
        set
        {
            if (SelectedEdge is null || value is not { } weight)
            {
                return;
            }

            SelectedEdge.Weight = Math.Max(0.01, (double)weight);
            OnPropertyChanged();
        }
    }

    public bool IsSelectMode
    {
        get => Mode == GraphEditorMode.Select;
        set
        {
            if (value && Mode != GraphEditorMode.Select)
            {
                Mode = GraphEditorMode.Select;
            }
        }
    }

    public bool IsAddNodeMode
    {
        get => Mode == GraphEditorMode.AddNode;
        set
        {
            if (value && Mode != GraphEditorMode.AddNode)
            {
                Mode = GraphEditorMode.AddNode;
            }
        }
    }

    public bool IsAddEdgeMode
    {
        get => Mode == GraphEditorMode.AddEdge;
        set
        {
            if (value && Mode != GraphEditorMode.AddEdge)
            {
                Mode = GraphEditorMode.AddEdge;
            }
        }
    }

    public string EditorHint => Mode switch
    {
        GraphEditorMode.AddNode => "Щёлкните по свободному месту холста, чтобы добавить вершину. Имя задаётся в свойствах.",
        GraphEditorMode.AddEdge => "Щёлкните по первой вершине, затем по второй. Вес ребра задаётся в свойствах.",
        _ => "Выберите вершину или ребро; вершины можно перетаскивать. Delete удаляет выбранный элемент.",
    };

    [ObservableProperty]
    private GraphNode? _startNode;

    [ObservableProperty]
    private GraphNode? _targetNode;

    [ObservableProperty]
    private GraphNode? _selectedNode;

    [ObservableProperty]
    private GraphEdge? _selectedEdge;

    [ObservableProperty]
    private Guid? _selectedNodeId;

    [ObservableProperty]
    private Guid? _selectedEdgeId;

    [ObservableProperty]
    private GraphEditorMode _mode = GraphEditorMode.Select;

    [ObservableProperty]
    private int _traversalAlgorithmIndex;

    [ObservableProperty]
    private int _mstAlgorithmIndex;

    [ObservableProperty]
    private int _matrixKindIndex;

    [ObservableProperty]
    private int _currentStepIndex = -1;

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [ObservableProperty]
    private bool _statusIsError;

    [ObservableProperty]
    private string _matrixText = string.Empty;

    [ObservableProperty]
    private string _matrixTitle = "Матрица";

    [ObservableProperty]
    private string _graphInfo = string.Empty;

    [ObservableProperty]
    private bool _hasSteps;

    [ObservableProperty]
    private bool _isPlaying;

    [ObservableProperty]
    private bool _isStepsExpanded = true;

    [ObservableProperty]
    private double _playbackInterval = 800;

    partial void OnSelectedNodeIdChanged(Guid? value)
    {
        SelectedNode = value is Guid id ? Document.FindNode(id) : null;
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(HasSelectedNode));
        OnPropertyChanged(nameof(SelectedNodeName));
    }

    partial void OnSelectedEdgeIdChanged(Guid? value)
    {
        SelectedEdge = value is Guid id ? Document.FindEdge(id) : null;
        OnPropertyChanged(nameof(HasSelection));
        OnPropertyChanged(nameof(HasSelectedEdge));
        OnPropertyChanged(nameof(SelectedEdgeWeight));
    }

    partial void OnSelectedNodeChanged(GraphNode? value)
    {
        OnPropertyChanged(nameof(HasSelectedNode));
        OnPropertyChanged(nameof(SelectedNodeName));
    }

    partial void OnSelectedEdgeChanged(GraphEdge? value)
    {
        OnPropertyChanged(nameof(HasSelectedEdge));
        OnPropertyChanged(nameof(SelectedEdgeWeight));
    }

    partial void OnModeChanged(GraphEditorMode value)
    {
        OnPropertyChanged(nameof(IsSelectMode));
        OnPropertyChanged(nameof(IsAddNodeMode));
        OnPropertyChanged(nameof(IsAddEdgeMode));
        OnPropertyChanged(nameof(EditorHint));
    }

    partial void OnCurrentStepIndexChanged(int value)
    {
        OnPropertyChanged(nameof(CurrentStep));
        OnPropertyChanged(nameof(CurrentStepTitle));
        OnPropertyChanged(nameof(CurrentStepDescription));
        OnPropertyChanged(nameof(StepPositionText));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));

        if (value >= Steps.Count - 1)
        {
            StopPlayback();
        }
    }

    partial void OnIsPlayingChanged(bool value) => OnPropertyChanged(nameof(PlayButtonText));

    partial void OnIsStepsExpandedChanged(bool value) => OnPropertyChanged(nameof(StepsToggleText));

    public string StepsToggleText => IsStepsExpanded ? "Свернуть шаги" : "Развернуть шаги";

    public string PlaybackIntervalText => $"{PlaybackInterval:0} мс";

    partial void OnPlaybackIntervalChanged(double value)
    {
        _timer.Interval = TimeSpan.FromMilliseconds(Math.Clamp(value, 150, 3000));
        OnPropertyChanged(nameof(PlaybackIntervalText));
    }

    partial void OnMatrixKindIndexChanged(int value) => RefreshMatrix();

    [RelayCommand]
    private void NewGraph()
    {
        var document = new GraphDocument
        {
            Name = Task switch
            {
                LabTask.MaxFlow => "Новая транспортная сеть",
                LabTask.Mst => "Новый граф для MST",
                LabTask.ShortestPath => "Новый граф для поиска пути",
                _ => "Новый граф",
            },
            IsDirected = IsMaxFlow || IsShortestPath,
        };

        SetDocument(document, preserveStatus: false);
        StatusMessage = "Создан пустой граф. Включите режим «Вершина», чтобы добавить вершины.";
        StatusIsError = false;
    }

    [RelayCommand]
    private void LoadSample()
    {
        SetDocument(CreateSample(Task), preserveStatus: false);
        StatusMessage = "Загружен демонстрационный граф.";
        StatusIsError = false;
    }

    [RelayCommand]
    private void ToggleSteps() => IsStepsExpanded = !IsStepsExpanded;

    [RelayCommand]
    private void DeleteSelected()
    {
        if (SelectedNodeId is Guid nodeId)
        {
            Document.RemoveNode(nodeId);
            SelectedNodeId = null;
            SelectedNode = null;
        }
        else if (SelectedEdgeId is Guid edgeId)
        {
            Document.RemoveEdge(edgeId);
            SelectedEdgeId = null;
            SelectedEdge = null;
        }
    }

    [RelayCommand]
    private void RunAlgorithm()
    {
        StopPlayback();
        ResetAlgorithmCore(clearStatus: true);

        if (StartNode is null)
        {
            SetError($"Выберите вершину: {StartLabel.ToLowerInvariant()}.");
            return;
        }

        if (ShowTarget && TargetNode is null)
        {
            SetError($"Выберите вершину: {TargetLabel.ToLowerInvariant()}.");
            return;
        }

        AlgorithmResult result;
        try
        {
            result = Task switch
            {
                LabTask.Traversal => TraversalAlgorithms.Run(
                    Document,
                    StartNode.Id,
                    TraversalAlgorithmIndex == 0 ? TraversalKind.BreadthFirst : TraversalKind.DepthFirst),
                LabTask.MaxFlow => MaxFlowAlgorithms.Run(Document, StartNode.Id, TargetNode!.Id),
                LabTask.Mst => MinimumSpanningTreeAlgorithms.Run(
                    Document,
                    MstAlgorithmIndex == 0 ? MstKind.Kruskal : MstKind.Prim,
                    StartNode.Id),
                _ => ShortestPathAlgorithms.Run(Document, StartNode.Id, TargetNode!.Id),
            };
        }
        catch (Exception exception)
        {
            SetError($"Ошибка выполнения алгоритма: {exception.Message}");
            return;
        }

        if (result.HasError)
        {
            SetError(result.Summary);
            return;
        }

        _lastResult = result;
        Steps.Clear();
        foreach (var step in result.Steps)
        {
            Steps.Add(step);
        }

        HasSteps = Steps.Count > 0;
        OnPropertyChanged(nameof(HasMstResult));
        CurrentStepIndex = Steps.Count > 0 ? 0 : -1;
        StatusMessage = result.Summary;
        StatusIsError = false;
        OnPropertyChanged(nameof(StepPositionText));
        OnPropertyChanged(nameof(CurrentStepTitle));
        OnPropertyChanged(nameof(CurrentStepDescription));
    }

    [RelayCommand]
    private void ResetAlgorithm()
    {
        ResetAlgorithmCore(clearStatus: true);
        StatusMessage = "Результаты алгоритма сброшены.";
        StatusIsError = false;
    }

    [RelayCommand]
    private void PreviousStep()
    {
        StopPlayback();
        if (CurrentStepIndex > 0)
        {
            CurrentStepIndex--;
        }
    }

    [RelayCommand]
    private void NextStep()
    {
        StopPlayback();
        if (CurrentStepIndex < Steps.Count - 1)
        {
            CurrentStepIndex++;
        }
    }

    [RelayCommand]
    private void PlayPause()
    {
        if (Steps.Count == 0)
        {
            RunAlgorithm();
            if (Steps.Count == 0)
            {
                return;
            }
        }

        if (IsPlaying)
        {
            StopPlayback();
            return;
        }

        if (CurrentStepIndex >= Steps.Count - 1)
        {
            CurrentStepIndex = 0;
        }

        IsPlaying = true;
        _timer.Start();
    }

    [RelayCommand]
    private async Task LoadGraphAsync()
    {
        try
        {
            var text = await FileService.OpenTextAsync(
                "Открыть граф",
                "Граф (JSON)",
                "*.json");

            if (text is null)
            {
                return;
            }

            var document = GraphSerializer.Deserialize(text);
            SetDocument(document, preserveStatus: false);
            StatusMessage = $"Граф «{document.Name}» загружен: вершин {document.Nodes.Count}, рёбер {document.Edges.Count}.";
            StatusIsError = false;
        }
        catch (Exception exception)
        {
            SetError($"Не удалось загрузить граф: {exception.Message}");
        }
    }

    [RelayCommand]
    private async Task SaveGraphAsync()
    {
        try
        {
            var json = GraphSerializer.Serialize(Document);
            var saved = await FileService.SaveTextAsync(
                "Сохранить граф",
                $"{SafeFileName(Document.Name)}.json",
                "Граф (JSON)",
                json,
                "*.json");

            if (saved)
            {
                StatusMessage = "Граф сохранён в JSON-файл.";
                StatusIsError = false;
            }
        }
        catch (Exception exception)
        {
            SetError($"Не удалось сохранить граф: {exception.Message}");
        }
    }

    [RelayCommand]
    private async Task ImportMatrixAsync()
    {
        try
        {
            var text = await FileService.OpenTextAsync(
                "Импортировать матрицу смежности",
                "CSV/TSV матрица",
                "*.csv",
                "*.tsv",
                "*.txt");

            if (text is null)
            {
                return;
            }

            var document = GraphMatrix.ParseAdjacencyCsv(text, Document.IsDirected);
            SetDocument(document, preserveStatus: false);
            StatusMessage = $"Матрица импортирована: вершин {document.Nodes.Count}, рёбер {document.Edges.Count}.";
            StatusIsError = false;
        }
        catch (Exception exception)
        {
            SetError($"Не удалось импортировать матрицу: {exception.Message}");
        }
    }

    [RelayCommand]
    private async Task ExportMatrixAsync()
    {
        try
        {
            var table = GraphMatrix.Build(Document, MatrixKindIndex == 0 ? MatrixKind.Adjacency : MatrixKind.Incidence);
            var csv = GraphMatrix.ToCsv(table);
            var saved = await FileService.SaveTextAsync(
                "Экспортировать матрицу",
                $"matrix_{SafeFileName(Document.Name)}.csv",
                "CSV-матрица",
                csv,
                "*.csv");

            if (saved)
            {
                StatusMessage = $"{table.Title} сохранена в CSV.";
                StatusIsError = false;
            }
        }
        catch (Exception exception)
        {
            SetError($"Не удалось экспортировать матрицу: {exception.Message}");
        }
    }

    [RelayCommand]
    private async Task ExportStepsAsync()
    {
        if (_lastResult is null || Steps.Count == 0)
        {
            SetError("Сначала выполните алгоритм.");
            return;
        }

        try
        {
            var text = BuildStepsText();
            var saved = await FileService.SaveTextAsync(
                "Сохранить протокол шагов",
                $"steps_{SafeFileName(Document.Name)}.txt",
                "Текстовый файл",
                text,
                "*.txt");

            if (saved)
            {
                StatusMessage = "Протокол шагов сохранён.";
                StatusIsError = false;
            }
        }
        catch (Exception exception)
        {
            SetError($"Не удалось сохранить протокол: {exception.Message}");
        }
    }

    [RelayCommand]
    private async Task SaveTreeAsync()
    {
        if (_lastResult is null || _lastResult.ResultEdges.Count == 0)
        {
            SetError("Сначала постройте минимальное остовное дерево.");
            return;
        }

        try
        {
            var json = SpanningTreeSerializer.Serialize(
                Document,
                _lastResult.ResultEdges,
                _lastResult.Value ?? 0);

            var saved = await FileService.SaveTextAsync(
                "Сохранить остовное дерево",
                $"mst_{SafeFileName(Document.Name)}.json",
                "Остовное дерево (JSON)",
                json,
                "*.json");

            if (saved)
            {
                StatusMessage = "Граф и остовное дерево сохранены.";
                StatusIsError = false;
            }
        }
        catch (Exception exception)
        {
            SetError($"Не удалось сохранить дерево: {exception.Message}");
        }
    }

    [RelayCommand]
    private async Task LoadTreeAsync()
    {
        try
        {
            var text = await FileService.OpenTextAsync(
                "Загрузить остовное дерево",
                "Остовное дерево (JSON)",
                "*.json");

            if (text is null)
            {
                return;
            }

            var snapshot = SpanningTreeSerializer.Deserialize(text);
            SetDocument(snapshot.Graph, preserveStatus: false);

            var nodeIds = snapshot.TreeEdgeIds
                .Select(id => Document.FindEdge(id))
                .Where(edge => edge is not null)
                .SelectMany(edge => new[] { edge!.FromId, edge.ToId })
                .Distinct()
                .ToList();

            var step = AlgorithmStep.Create(
                "Загружено сохранённое остовное дерево",
                $"Загружен граф «{snapshot.Graph.Name}». Вес дерева: {snapshot.TotalWeight:0.###}. " +
                $"Рёбер в дереве: {snapshot.TreeEdgeIds.Count}. Зелёным выделены рёбра сохранённого дерева.",
                successNodes: nodeIds,
                successEdges: snapshot.TreeEdgeIds,
                dimOthers: true);

            _lastResult = new AlgorithmResult
            {
                Steps = [step],
                Summary = $"Загружено остовное дерево, вес {snapshot.TotalWeight:0.###}.",
                Value = snapshot.TotalWeight,
                ResultEdges = snapshot.TreeEdgeIds,
                ResultNodes = nodeIds,
            };

            Steps.Clear();
            Steps.Add(step);
            HasSteps = true;
            CurrentStepIndex = 0;
            StatusMessage = _lastResult.Summary;
            StatusIsError = false;
            OnPropertyChanged(nameof(HasMstResult));
            OnPropertyChanged(nameof(StepPositionText));
        }
        catch (Exception exception)
        {
            SetError($"Не удалось загрузить остовное дерево: {exception.Message}");
        }
    }

    private void SetDocument(GraphDocument document, bool preserveStatus)
    {
        StopPlayback();
        Document = document;
        SelectedNodeId = null;
        SelectedEdgeId = null;
        SelectedNode = null;
        SelectedEdge = null;
        ResetAlgorithmCore(clearStatus: false);

        var nodes = Document.Nodes;
        StartNode = nodes.Count == 0
            ? null
            : FindPreferredNode(Task == LabTask.MaxFlow ? "S" : "A") ?? nodes[0];
        TargetNode = nodes.Count == 0
            ? null
            : FindPreferredNode(Task switch
            {
                LabTask.MaxFlow => "T",
                LabTask.ShortestPath => "F",
                _ => "H",
            }) ?? nodes[^1];

        RefreshGraphInfo();
        RefreshMatrix();
        OnPropertyChanged(nameof(IsDirected));

        if (!preserveStatus)
        {
            StatusMessage = "Граф готов к редактированию.";
            StatusIsError = false;
        }
    }

    private void OnDocumentChanged(object? sender, GraphChangedEventArgs e)
    {
        if (e.Kind == GraphChangeKind.Position)
        {
            return;
        }

        var hadAlgorithm = Steps.Count > 0 || _lastResult is not null;
        if (hadAlgorithm)
        {
            ResetAlgorithmCore(clearStatus: false);
            StatusMessage = "Граф изменён — выполните алгоритм заново.";
            StatusIsError = false;
        }

        if (StartNode is null || !Document.Nodes.Contains(StartNode))
        {
            StartNode = Document.Nodes.Count == 0
                ? null
                : FindPreferredNode(Task == LabTask.MaxFlow ? "S" : "A") ?? Document.Nodes[0];
        }

        if (TargetNode is null || !Document.Nodes.Contains(TargetNode))
        {
            TargetNode = Document.Nodes.Count == 0
                ? null
                : FindPreferredNode(Task switch
                {
                    LabTask.MaxFlow => "T",
                    LabTask.ShortestPath => "F",
                    _ => "H",
                }) ?? Document.Nodes[^1];
        }

        OnPropertyChanged(nameof(SelectedNodeName));
        OnPropertyChanged(nameof(SelectedEdgeWeight));
        OnPropertyChanged(nameof(HasMstResult));
        RefreshGraphInfo();
        RefreshMatrix();
    }

    private void ResetAlgorithmCore(bool clearStatus)
    {
        StopPlayback();
        Steps.Clear();
        HasSteps = false;
        _lastResult = null;
        CurrentStepIndex = -1;
        OnPropertyChanged(nameof(CurrentStep));
        OnPropertyChanged(nameof(CurrentStepTitle));
        OnPropertyChanged(nameof(CurrentStepDescription));
        OnPropertyChanged(nameof(StepPositionText));
        OnPropertyChanged(nameof(CanGoPrevious));
        OnPropertyChanged(nameof(CanGoNext));
        OnPropertyChanged(nameof(HasMstResult));

        if (clearStatus)
        {
            StatusMessage = string.Empty;
            StatusIsError = false;
        }
    }

    private void StopPlayback()
    {
        _timer.Stop();
        if (IsPlaying)
        {
            IsPlaying = false;
        }
    }

    private void SetError(string message)
    {
        StatusMessage = message;
        StatusIsError = true;
        OnPropertyChanged(nameof(StatusMessage));
    }

    private GraphNode? FindPreferredNode(string name) => Document.FindNodeByName(name);

    private void RefreshGraphInfo() =>
        GraphInfo = $"Вершин: {Document.Nodes.Count}   ·   Рёбер: {Document.Edges.Count}";

    private void RefreshMatrix()
    {
        if (Document.Nodes.Count == 0)
        {
            MatrixTitle = "Матрица";
            MatrixText = "Граф пуст — добавьте вершины, чтобы построить матрицу.";
            return;
        }

        try
        {
            var table = GraphMatrix.Build(
                Document,
                MatrixKindIndex == 0 ? MatrixKind.Adjacency : MatrixKind.Incidence);
            MatrixTitle = table.Title;
            MatrixText = GraphMatrix.ToDisplayText(table);
        }
        catch (Exception exception)
        {
            MatrixTitle = "Матрица";
            MatrixText = $"Не удалось построить матрицу: {exception.Message}";
        }
    }

    private string BuildStepsText()
    {
        var builder = new StringBuilder();
        builder.AppendLine("Лабораторная работа №5 — алгоритмы на графах");
        builder.AppendLine(Title);
        builder.AppendLine($"Граф: {Document.Name}; вершин {Document.Nodes.Count}, рёбер {Document.Edges.Count}.");
        builder.AppendLine($"Итог: {_lastResult?.Summary}");
        builder.AppendLine();

        for (var i = 0; i < Steps.Count; i++)
        {
            builder.AppendLine($"{i + 1}. {Steps[i].Title}");
            builder.AppendLine(Steps[i].Description);
            builder.AppendLine();
        }

        return builder.ToString();
    }

    private static string SafeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var safe = new string(name.Select(character => invalid.Contains(character) ? '_' : character).ToArray());
        return string.IsNullOrWhiteSpace(safe) ? "graph" : safe;
    }

    private static GraphDocument CreateSample(LabTask task) => task switch
    {
        LabTask.Traversal => SampleGraphs.Traversal(),
        LabTask.MaxFlow => SampleGraphs.TransportNetwork(),
        LabTask.Mst => SampleGraphs.SpanningTree(),
        _ => SampleGraphs.ShortestPath(),
    };
}
