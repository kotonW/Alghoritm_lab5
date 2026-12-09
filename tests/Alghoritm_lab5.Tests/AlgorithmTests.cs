using Alghoritm_lab5.Core.Algorithms;
using Alghoritm_lab5.Core.Models;
using Alghoritm_lab5.Core.Samples;
using Alghoritm_lab5.Core.Serialization;

namespace Alghoritm_lab5.Tests;

public sealed class AlgorithmTests
{
    [Fact]
    public void Bfs_VisitsAllVerticesInBreadthFirstOrder()
    {
        var graph = SampleGraphs.Traversal();
        var start = graph.FindNodeByName("A")!;

        var result = TraversalAlgorithms.Run(graph, start.Id, TraversalKind.BreadthFirst);

        Assert.False(result.HasError);
        var order = result.ResultNodes.Select(id => graph.FindNode(id)!.Name).ToList();
        Assert.Equal(["A", "B", "C", "D", "E", "F", "G", "H"], order);
    }

    [Fact]
    public void Dfs_VisitsEveryVertexExactlyOnce()
    {
        var graph = SampleGraphs.Traversal();
        var start = graph.FindNodeByName("A")!;

        var result = TraversalAlgorithms.Run(graph, start.Id, TraversalKind.DepthFirst);

        Assert.False(result.HasError);
        Assert.Equal(graph.Nodes.Count, result.ResultNodes.Distinct().Count());
        Assert.Equal(
            graph.Nodes.Count,
            result.Steps.Count(step => step.Title.StartsWith("Входим", StringComparison.Ordinal)));
    }

    [Fact]
    public void FordFulkerson_FindsMaximumFlowAndRespectsCapacities()
    {
        var graph = SampleGraphs.TransportNetwork();
        var source = graph.FindNodeByName("S")!;
        var sink = graph.FindNodeByName("T")!;

        var result = MaxFlowAlgorithms.Run(graph, source.Id, sink.Id);

        Assert.False(result.HasError);
        Assert.Equal(23d, result.Value!.Value, 3);
        foreach (var edge in graph.Edges)
        {
            Assert.InRange(result.EdgeValues[edge.Id], 0, edge.Weight + 1e-9);
        }

        Assert.NotEmpty(result.Steps);
        Assert.Contains(
            result.Steps,
            step => step.Title.Contains("Максимальный поток", StringComparison.Ordinal));
    }

    [Fact]
    public void Kruskal_BuildsMinimumSpanningTree()
    {
        var graph = SampleGraphs.SpanningTree();

        var result = MinimumSpanningTreeAlgorithms.Run(graph, MstKind.Kruskal);

        Assert.False(result.HasError);
        Assert.Equal(39d, result.Value!.Value, 3);
        Assert.Equal(graph.Nodes.Count - 1, result.ResultEdges.Count);
    }

    [Fact]
    public void Prim_BuildsMinimumSpanningTree()
    {
        var graph = SampleGraphs.SpanningTree();
        var start = graph.FindNodeByName("D")!;

        var result = MinimumSpanningTreeAlgorithms.Run(graph, MstKind.Prim, start.Id);

        Assert.False(result.HasError);
        Assert.Equal(39d, result.Value!.Value, 3);
        Assert.Equal(graph.Nodes.Count - 1, result.ResultEdges.Count);
    }

    [Fact]
    public void Dijkstra_FindsShortestPathBetweenSelectedVertices()
    {
        var graph = SampleGraphs.ShortestPath();
        var source = graph.FindNodeByName("A")!;
        var target = graph.FindNodeByName("F")!;

        var result = ShortestPathAlgorithms.Run(graph, source.Id, target.Id);

        Assert.False(result.HasError);
        Assert.Equal(14d, result.Value!.Value, 3);
        var path = result.ResultNodes.Select(id => graph.FindNode(id)!.Name).ToList();
        Assert.Equal(["A", "C", "E", "D", "F"], path);
    }

    [Fact]
    public void Dijkstra_ReportsUnreachableTarget()
    {
        var graph = new GraphDocument();
        var a = graph.AddNode("A");
        var b = graph.AddNode("B");
        graph.AddNode("C");

        var result = ShortestPathAlgorithms.Run(graph, a.Id, b.Id);

        Assert.False(result.HasError);
        Assert.NotNull(result.Summary);
        Assert.Contains("не существует", result.Summary, StringComparison.Ordinal);
        Assert.Empty(result.ResultNodes);
    }

    [Fact]
    public void GraphSerializer_PreservesGraph()
    {
        var graph = SampleGraphs.Traversal();

        var json = GraphSerializer.Serialize(graph);
        var restored = GraphSerializer.Deserialize(json);

        Assert.Equal(graph.Name, restored.Name);
        Assert.Equal(graph.IsDirected, restored.IsDirected);
        Assert.Equal(graph.Nodes.Count, restored.Nodes.Count);
        Assert.Equal(graph.Edges.Count, restored.Edges.Count);
        Assert.Equal(
            graph.Nodes.Select(node => (node.Id, node.Name, node.X, node.Y)),
            restored.Nodes.Select(node => (node.Id, node.Name, node.X, node.Y)));
    }

    [Fact]
    public void AdjacencyMatrix_RoundTripsThroughCsv()
    {
        var graph = SampleGraphs.SpanningTree();

        var table = GraphMatrix.BuildAdjacency(graph);
        var csv = GraphMatrix.ToCsv(table);
        var restored = GraphMatrix.ParseAdjacencyCsv(csv, directed: false);

        Assert.Equal(graph.Nodes.Count, restored.Nodes.Count);
        Assert.Equal(graph.Edges.Count, restored.Edges.Count);
        Assert.Equal(
            graph.Edges.Select(edge => edge.Weight).OrderBy(value => value),
            restored.Edges.Select(edge => edge.Weight).OrderBy(value => value));
    }

    [Fact]
    public void SpanningTreeSerializer_KeepsTreeEdges()
    {
        var graph = SampleGraphs.SpanningTree();
        var result = MinimumSpanningTreeAlgorithms.Run(graph, MstKind.Kruskal);

        var json = SpanningTreeSerializer.Serialize(graph, result.ResultEdges, result.Value ?? 0);
        var snapshot = SpanningTreeSerializer.Deserialize(json);

        Assert.Equal(result.ResultEdges.Count, snapshot.TreeEdgeIds.Count);
        Assert.Equal(result.Value ?? 0, snapshot.TotalWeight, 3);
        Assert.Equal(graph.Edges.Count, snapshot.Graph.Edges.Count);
    }
}
