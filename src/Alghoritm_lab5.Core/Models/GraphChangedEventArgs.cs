namespace Alghoritm_lab5.Core.Models;

public enum GraphChangeKind
{
    /// <summary>Добавлена или удалена вершина/ребро.</summary>
    Structure,

    /// <summary>Изменено имя, вес или ориентация графа.</summary>
    Property,

    /// <summary>Изменены только координаты вершины (на результат алгоритма не влияет).</summary>
    Position,
}

public sealed class GraphChangedEventArgs(GraphChangeKind kind, object? source = null) : EventArgs
{
    public GraphChangeKind Kind { get; } = kind;

    public object? Source { get; } = source;
}
