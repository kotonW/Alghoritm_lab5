namespace Alghoritm_lab5.Core.Algorithms;

/// <summary>Один кадр визуальной демонстрации алгоритма.</summary>
public sealed class AlgorithmStep
{
    private static readonly IReadOnlySet<Guid> EmptySet = new HashSet<Guid>();

    public required string Title { get; init; }

    public required string Description { get; init; }

    public IReadOnlySet<Guid> AccentNodes { get; init; } = EmptySet;

    public IReadOnlySet<Guid> SuccessNodes { get; init; } = EmptySet;

    public IReadOnlySet<Guid> WarningNodes { get; init; } = EmptySet;

    public IReadOnlySet<Guid> AccentEdges { get; init; } = EmptySet;

    public IReadOnlySet<Guid> SuccessEdges { get; init; } = EmptySet;

    public IReadOnlySet<Guid> WarningEdges { get; init; } = EmptySet;

    /// <summary>Подписи-бейджи под вершинами: порядок обхода, расстояние и т. п.</summary>
    public IReadOnlyDictionary<Guid, string> NodeLabels { get; init; } = new Dictionary<Guid, string>();

    /// <summary>Подписи на рёбрах: «поток / пропускная способность» и т. п.</summary>
    public IReadOnlyDictionary<Guid, string> EdgeLabels { get; init; } = new Dictionary<Guid, string>();

    /// <summary>Приглушить элементы, не участвующие в текущем шаге.</summary>
    public bool DimOthers { get; init; }

    public static AlgorithmStep Create(
        string title,
        string description,
        IEnumerable<Guid>? accentNodes = null,
        IEnumerable<Guid>? successNodes = null,
        IEnumerable<Guid>? warningNodes = null,
        IEnumerable<Guid>? accentEdges = null,
        IEnumerable<Guid>? successEdges = null,
        IEnumerable<Guid>? warningEdges = null,
        IReadOnlyDictionary<Guid, string>? nodeLabels = null,
        IReadOnlyDictionary<Guid, string>? edgeLabels = null,
        bool dimOthers = false) =>
        new()
        {
            Title = title,
            Description = description,
            AccentNodes = ToSet(accentNodes),
            SuccessNodes = ToSet(successNodes),
            WarningNodes = ToSet(warningNodes),
            AccentEdges = ToSet(accentEdges),
            SuccessEdges = ToSet(successEdges),
            WarningEdges = ToSet(warningEdges),
            NodeLabels = nodeLabels ?? new Dictionary<Guid, string>(),
            EdgeLabels = edgeLabels ?? new Dictionary<Guid, string>(),
            DimOthers = dimOthers,
        };

    private static IReadOnlySet<Guid> ToSet(IEnumerable<Guid>? source) =>
        source is null ? EmptySet : new HashSet<Guid>(source);
}
