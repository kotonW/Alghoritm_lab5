using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Alghoritm_lab5.Core.Models;

/// <summary>Документ графа: вершины, рёбра и признак ориентированности.</summary>
public sealed partial class GraphDocument : ObservableObject
{
    private readonly HashSet<GraphNode> _trackedNodes = [];
    private readonly HashSet<GraphEdge> _trackedEdges = [];

    public GraphDocument()
    {
        Nodes.CollectionChanged += OnNodesCollectionChanged;
        Edges.CollectionChanged += OnEdgesCollectionChanged;
    }

    public ObservableCollection<GraphNode> Nodes { get; } = [];

    public ObservableCollection<GraphEdge> Edges { get; } = [];

    [ObservableProperty]
    private string _name = "Новый граф";

    [ObservableProperty]
    private bool _isDirected;

    public event EventHandler<GraphChangedEventArgs>? Changed;

    public GraphNode? FindNode(Guid id) => Nodes.FirstOrDefault(node => node.Id == id);

    public GraphEdge? FindEdge(Guid id) => Edges.FirstOrDefault(edge => edge.Id == id);

    public GraphNode? FindNodeByName(string name) =>
        Nodes.FirstOrDefault(node => string.Equals(node.Name, name, StringComparison.OrdinalIgnoreCase));

    public GraphEdge? FindEdgeBetween(Guid fromId, Guid toId)
    {
        if (IsDirected)
        {
            return Edges.FirstOrDefault(edge => edge.FromId == fromId && edge.ToId == toId);
        }

        return Edges.FirstOrDefault(edge =>
            (edge.FromId == fromId && edge.ToId == toId) ||
            (edge.FromId == toId && edge.ToId == fromId));
    }

    public GraphNode AddNode(string? name = null, double x = 0, double y = 0)
    {
        var node = new GraphNode
        {
            Name = string.IsNullOrWhiteSpace(name) ? NextNodeName() : name.Trim(),
            X = x,
            Y = y,
        };

        Nodes.Add(node);
        return node;
    }

    /// <summary>Добавляет ребро. Возвращает существующее ребро, если такое уже есть.</summary>
    public GraphEdge? AddEdge(Guid fromId, Guid toId, double weight = 1)
    {
        if (fromId == toId)
        {
            return null;
        }

        if (FindNode(fromId) is null || FindNode(toId) is null)
        {
            return null;
        }

        var existing = FindEdgeBetween(fromId, toId);
        if (existing is not null)
        {
            return existing;
        }

        var edge = new GraphEdge
        {
            FromId = fromId,
            ToId = toId,
            Weight = Math.Max(0.01, weight),
        };

        Edges.Add(edge);
        return edge;
    }

    public void RemoveNode(Guid id)
    {
        var node = FindNode(id);
        if (node is null)
        {
            return;
        }

        var incident = Edges.Where(edge => edge.FromId == id || edge.ToId == id).ToList();
        foreach (var edge in incident)
        {
            Edges.Remove(edge);
        }

        Nodes.Remove(node);
    }

    public void RemoveEdge(Guid id)
    {
        var edge = FindEdge(id);
        if (edge is not null)
        {
            Edges.Remove(edge);
        }
    }

    /// <summary>Исходящие (для неориентированного графа — все инцидентные) рёбра.</summary>
    public IEnumerable<(GraphEdge Edge, GraphNode Other)> GetOutgoing(GraphNode node)
    {
        foreach (var edge in Edges)
        {
            if (edge.FromId == node.Id && FindNode(edge.ToId) is { } to)
            {
                yield return (edge, to);
            }
            else if (!IsDirected && edge.ToId == node.Id && FindNode(edge.FromId) is { } from)
            {
                yield return (edge, from);
            }
        }
    }

    public IEnumerable<(GraphEdge Edge, GraphNode Other)> GetOutgoing(Guid nodeId)
    {
        var node = FindNode(nodeId);
        return node is null ? [] : GetOutgoing(node);
    }

    public GraphDocument Clone()
    {
        var copy = new GraphDocument
        {
            Name = Name,
            IsDirected = IsDirected,
        };

        foreach (var node in Nodes)
        {
            copy.Nodes.Add(node.Clone());
        }

        foreach (var edge in Edges)
        {
            copy.Edges.Add(edge.Clone());
        }

        return copy;
    }

    public string NextNodeName()
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";

        foreach (var letter in alphabet)
        {
            var candidate = letter.ToString();
            if (FindNodeByName(candidate) is null)
            {
                return candidate;
            }
        }

        var index = 1;
        while (FindNodeByName($"V{index}") is not null)
        {
            index++;
        }

        return $"V{index}";
    }

    /// <summary>Упорядоченный список смежности — удобно для экспорта и отладки.</summary>
    public string BuildAdjacencyList()
    {
        var lines = new List<string>();
        foreach (var node in Nodes)
        {
            var targets = GetOutgoing(node)
                .Select(pair => $"{pair.Other.Name} ({pair.Edge.Weight:0.###})")
                .ToList();

            lines.Add($"{node.Name}: {(targets.Count == 0 ? "—" : string.Join(", ", targets))}");
        }

        return string.Join(Environment.NewLine, lines);
    }

    private void OnNodesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        SyncNodeSubscriptions();
        RaiseChanged(GraphChangeKind.Structure);
    }

    private void OnEdgesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        SyncEdgeSubscriptions();
        RaiseChanged(GraphChangeKind.Structure);
    }

    private void SyncNodeSubscriptions()
    {
        foreach (var node in Nodes)
        {
            if (_trackedNodes.Add(node))
            {
                node.PropertyChanged += OnNodePropertyChanged;
            }
        }

        foreach (var stale in _trackedNodes.Where(node => !Nodes.Contains(node)).ToList())
        {
            stale.PropertyChanged -= OnNodePropertyChanged;
            _trackedNodes.Remove(stale);
        }
    }

    private void SyncEdgeSubscriptions()
    {
        foreach (var edge in Edges)
        {
            if (_trackedEdges.Add(edge))
            {
                edge.PropertyChanged += OnEdgePropertyChanged;
            }
        }

        foreach (var stale in _trackedEdges.Where(edge => !Edges.Contains(edge)).ToList())
        {
            stale.PropertyChanged -= OnEdgePropertyChanged;
            _trackedEdges.Remove(stale);
        }
    }

    private void OnNodePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        var kind = e.PropertyName is nameof(GraphNode.X) or nameof(GraphNode.Y)
            ? GraphChangeKind.Position
            : GraphChangeKind.Property;

        RaiseChanged(kind, sender);
    }

    private void OnEdgePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        RaiseChanged(GraphChangeKind.Property, sender);
    }

    partial void OnIsDirectedChanged(bool value) => RaiseChanged(GraphChangeKind.Property);

    partial void OnNameChanged(string value) => RaiseChanged(GraphChangeKind.Property);

    private void RaiseChanged(GraphChangeKind kind, object? source = null) =>
        Changed?.Invoke(this, new GraphChangedEventArgs(kind, source));
}
