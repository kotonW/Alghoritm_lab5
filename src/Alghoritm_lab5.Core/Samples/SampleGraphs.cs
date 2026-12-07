using Alghoritm_lab5.Core.Models;

namespace Alghoritm_lab5.Core.Samples;

/// <summary>Демонстрационные графы для каждого задания.</summary>
public static class SampleGraphs
{
    public static GraphDocument Traversal() => Build(
        "Пример для обхода",
        directed: false,
        nodes:
        [
            ("A", 110.0, 120.0),
            ("B", 300.0, 70.0),
            ("C", 300.0, 260.0),
            ("D", 490.0, 90.0),
            ("E", 490.0, 290.0),
            ("F", 670.0, 140.0),
            ("G", 670.0, 330.0),
            ("H", 840.0, 240.0),
        ],
        edges:
        [
            ("A", "B", 4.0),
            ("A", "C", 2.0),
            ("B", "C", 1.0),
            ("B", "D", 5.0),
            ("C", "D", 3.0),
            ("C", "E", 8.0),
            ("D", "F", 6.0),
            ("E", "F", 2.0),
            ("E", "G", 7.0),
            ("F", "G", 3.0),
            ("F", "H", 9.0),
            ("G", "H", 4.0),
        ]);

    /// <summary>Классическая транспортная сеть с максимальным потоком 23.</summary>
    public static GraphDocument TransportNetwork() => Build(
        "Транспортная сеть",
        directed: true,
        nodes:
        [
            ("S", 90.0, 250.0),
            ("A", 300.0, 90.0),
            ("B", 300.0, 410.0),
            ("C", 540.0, 80.0),
            ("D", 540.0, 410.0),
            ("T", 790.0, 250.0),
        ],
        edges:
        [
            ("S", "A", 16.0),
            ("S", "B", 13.0),
            ("A", "B", 10.0),
            ("B", "A", 4.0),
            ("A", "C", 12.0),
            ("C", "B", 9.0),
            ("B", "D", 14.0),
            ("D", "C", 7.0),
            ("C", "T", 20.0),
            ("D", "T", 4.0),
        ]);

    public static GraphDocument SpanningTree() => Build(
        "Пример для MST",
        directed: false,
        nodes:
        [
            ("A", 110.0, 120.0),
            ("B", 320.0, 75.0),
            ("C", 560.0, 110.0),
            ("D", 250.0, 310.0),
            ("E", 500.0, 330.0),
            ("F", 720.0, 250.0),
            ("G", 840.0, 410.0),
        ],
        edges:
        [
            ("A", "B", 7.0),
            ("A", "D", 5.0),
            ("B", "C", 8.0),
            ("B", "D", 9.0),
            ("B", "E", 7.0),
            ("C", "E", 5.0),
            ("D", "E", 15.0),
            ("D", "F", 6.0),
            ("E", "F", 8.0),
            ("E", "G", 9.0),
            ("F", "G", 11.0),
        ]);

    public static GraphDocument ShortestPath() => Build(
        "Пример для поиска пути",
        directed: true,
        nodes:
        [
            ("A", 100.0, 260.0),
            ("B", 310.0, 90.0),
            ("C", 310.0, 410.0),
            ("D", 550.0, 100.0),
            ("E", 550.0, 400.0),
            ("F", 790.0, 240.0),
        ],
        edges:
        [
            ("A", "B", 4.0),
            ("A", "C", 2.0),
            ("B", "C", 5.0),
            ("B", "D", 10.0),
            ("C", "E", 3.0),
            ("E", "D", 4.0),
            ("D", "F", 5.0),
            ("E", "F", 12.0),
        ]);

    private static GraphDocument Build(
        string name,
        bool directed,
        IReadOnlyList<(string Name, double X, double Y)> nodes,
        IReadOnlyList<(string From, string To, double Weight)> edges)
    {
        var graph = new GraphDocument
        {
            Name = name,
            IsDirected = directed,
        };

        foreach (var (nodeName, x, y) in nodes)
        {
            graph.AddNode(nodeName, x, y);
        }

        foreach (var (from, to, weight) in edges)
        {
            var fromNode = graph.FindNodeByName(from) ?? throw new InvalidOperationException($"Нет вершины {from}.");
            var toNode = graph.FindNodeByName(to) ?? throw new InvalidOperationException($"Нет вершины {to}.");
            graph.AddEdge(fromNode.Id, toNode.Id, weight);
        }

        return graph;
    }
}
