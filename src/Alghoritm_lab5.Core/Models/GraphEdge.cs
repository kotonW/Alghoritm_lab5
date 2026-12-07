using CommunityToolkit.Mvvm.ComponentModel;

namespace Alghoritm_lab5.Core.Models;

/// <summary>
/// Ребро графа. Для транспортной сети <see cref="Weight"/> — пропускная способность,
/// для взвешенного графа — вес ребра.
/// </summary>
public sealed partial class GraphEdge : ObservableObject
{
    public Guid Id { get; init; } = Guid.NewGuid();

    public Guid FromId { get; set; }

    public Guid ToId { get; set; }

    [ObservableProperty]
    private double _weight = 1;

    public GraphEdge Clone() => new()
    {
        Id = Id,
        FromId = FromId,
        ToId = ToId,
        Weight = Weight,
    };
}
