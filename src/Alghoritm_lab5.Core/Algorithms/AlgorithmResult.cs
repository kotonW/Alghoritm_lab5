namespace Alghoritm_lab5.Core.Algorithms;

/// <summary>Результат работы алгоритма: последовательность шагов и итоговые данные.</summary>
public sealed class AlgorithmResult
{
    public required IReadOnlyList<AlgorithmStep> Steps { get; init; }

    public string Summary { get; init; } = string.Empty;

    public double? Value { get; init; }

    public IReadOnlyList<Guid> ResultEdges { get; init; } = [];

    public IReadOnlyList<Guid> ResultNodes { get; init; } = [];

    public IReadOnlyDictionary<Guid, double> EdgeValues { get; init; } = new Dictionary<Guid, double>();

    public bool HasError { get; init; }

    public static AlgorithmResult Error(string message) => new()
    {
        Steps = [],
        Summary = message,
        HasError = true,
    };
}
