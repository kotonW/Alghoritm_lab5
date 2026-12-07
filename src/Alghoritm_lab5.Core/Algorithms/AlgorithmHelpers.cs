using System.Globalization;
using Alghoritm_lab5.Core.Models;

namespace Alghoritm_lab5.Core.Algorithms;

internal static class AlgorithmHelpers
{
    public static string W(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

    public static IEnumerable<(GraphEdge Edge, GraphNode Other)> OrderedNeighbours(GraphDocument graph, GraphNode node) =>
        graph.GetOutgoing(node)
            .OrderBy(pair => pair.Other.Name, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(pair => pair.Edge.Weight)
            .ThenBy(pair => pair.Edge.Id);

    public static string NodeName(GraphDocument graph, Guid id) =>
        graph.FindNode(id)?.Name ?? "?";

    public static string EdgeName(GraphDocument graph, GraphEdge edge) =>
        $"{NodeName(graph, edge.FromId)}—{NodeName(graph, edge.ToId)}";

    public static string JoinNames(IEnumerable<string> names) => string.Join(", ", names);
}
