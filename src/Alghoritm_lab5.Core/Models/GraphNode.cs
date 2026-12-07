using CommunityToolkit.Mvvm.ComponentModel;

namespace Alghoritm_lab5.Core.Models;

/// <summary>Вершина графа. Координаты задаются в логических пикселях холста.</summary>
public sealed partial class GraphNode : ObservableObject
{
    public Guid Id { get; init; } = Guid.NewGuid();

    [ObservableProperty]
    private string _name = "A";

    [ObservableProperty]
    private double _x;

    [ObservableProperty]
    private double _y;

    public GraphNode Clone() => new()
    {
        Id = Id,
        Name = Name,
        X = X,
        Y = Y,
    };
}
