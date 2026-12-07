using Alghoritm_lab5.Core.Models;

namespace Alghoritm_lab5.Core.Algorithms;

public enum MstKind
{
    Kruskal,
    Prim,
}

/// <summary>Построение минимального остовного дерева (Краскал и Прим).</summary>
public static class MinimumSpanningTreeAlgorithms
{
    public static AlgorithmResult Run(GraphDocument graph, MstKind kind, Guid? primStartId = null)
    {
        if (graph.Nodes.Count == 0)
        {
            return AlgorithmResult.Error("Граф пуст.");
        }

        if (graph.Edges.Count == 0)
        {
            return AlgorithmResult.Error("В графе нет рёбер — остовное дерево построить нельзя.");
        }

        if (graph.Edges.Any(edge => edge.Weight < 0))
        {
            return AlgorithmResult.Error("Веса рёбер не могут быть отрицательными.");
        }

        return kind == MstKind.Kruskal
            ? Kruskal(graph)
            : Prim(graph, primStartId);
    }

    private static AlgorithmResult Kruskal(GraphDocument graph)
    {
        var steps = new List<AlgorithmStep>();
        var nodes = graph.Nodes.ToList();
        var index = nodes.Select((node, i) => (node.Id, i)).ToDictionary(pair => pair.Id, pair => pair.i);
        var dsu = new DisjointSet(nodes.Count);
        var orderedEdges = graph.Edges
            .Where(edge => edge.FromId != edge.ToId && index.ContainsKey(edge.FromId) && index.ContainsKey(edge.ToId))
            .OrderBy(edge => edge.Weight)
            .ThenBy(edge => AlgorithmHelpers.NodeName(graph, edge.FromId), StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(edge => AlgorithmHelpers.NodeName(graph, edge.ToId), StringComparer.CurrentCultureIgnoreCase)
            .ToList();

        var tree = new List<GraphEdge>();
        var total = 0.0;

        steps.Add(AlgorithmStep.Create(
            "Краскал: подготовка",
            "Нужно соединить все вершины без циклов с минимальной суммой весов. Краскал сортирует рёбра по весу " +
            "и берёт очередное самое лёгкое, если оно не замыкает цикл. Сначала каждая вершина — отдельная компонента связности. " +
            $"Рёбра по возрастанию веса: " +
            string.Join(", ", orderedEdges.Take(20).Select(edge =>
                $"{AlgorithmHelpers.EdgeName(graph, edge)}={AlgorithmHelpers.W(edge.Weight)}")) +
            (orderedEdges.Count > 20 ? " …" : string.Empty) + ".",
            dimOthers: true));

        foreach (var edge in orderedEdges)
        {
            if (tree.Count == nodes.Count - 1)
            {
                break;
            }

            var from = index[edge.FromId];
            var to = index[edge.ToId];

            if (dsu.Find(from) == dsu.Find(to))
            {
                steps.Add(AlgorithmStep.Create(
                    $"Пропускаем ребро {AlgorithmHelpers.EdgeName(graph, edge)} ({AlgorithmHelpers.W(edge.Weight)})",
                    "Концы ребра уже в одной компоненте: добавление замкнуло бы цикл. Пропускаем его.",
                    accentNodes: [edge.FromId, edge.ToId],
                    successEdges: tree.Select(item => item.Id),
                    warningEdges: [edge.Id]));
                continue;
            }

            dsu.Union(from, to);
            tree.Add(edge);
            total += edge.Weight;

            steps.Add(AlgorithmStep.Create(
                $"Берём ребро {AlgorithmHelpers.EdgeName(graph, edge)} ({AlgorithmHelpers.W(edge.Weight)})",
                $"Концы ребра в разных компонентах — цикл не возникает. Включаем его в дерево; " +
                $"рёбер: {tree.Count} из {nodes.Count - 1}, суммарный вес: {AlgorithmHelpers.W(total)}.",
                accentNodes: [edge.FromId, edge.ToId],
                successEdges: tree.Select(item => item.Id)));
        }

        return Finish(graph, steps, tree, total, "Краскал");
    }

    private static AlgorithmResult Prim(GraphDocument graph, Guid? startId)
    {
        var steps = new List<AlgorithmStep>();
        var nodes = graph.Nodes.ToList();
        var index = nodes.Select((node, i) => (node.Id, i)).ToDictionary(pair => pair.Id, pair => pair.i);
        var visited = new bool[nodes.Count];
        var tree = new List<GraphEdge>();
        var total = 0.0;
        var start = startId is Guid id && index.ContainsKey(id) ? index[id] : 0;

        visited[start] = true;

        steps.Add(AlgorithmStep.Create(
            "Прим: подготовка",
            "Дерево растёт из стартовой вершины. На каждом шаге берётся минимальное ребро, соединяющее дерево " +
            "с вершиной вне его: более дешёвого способа присоединить эту вершину всё равно нет. " +
            $"Стартовая вершина — {nodes[start].Name}.",
            accentNodes: [nodes[start].Id],
            dimOthers: true));

        while (tree.Count < nodes.Count - 1)
        {
            GraphEdge? best = null;
            var bestOther = -1;
            var bestWeight = double.PositiveInfinity;

            foreach (var edge in graph.Edges)
            {
                if (edge.FromId == edge.ToId ||
                    !index.TryGetValue(edge.FromId, out var from) ||
                    !index.TryGetValue(edge.ToId, out var to))
                {
                    continue;
                }

                int other;
                if (visited[from] && !visited[to])
                {
                    other = to;
                }
                else if (visited[to] && !visited[from])
                {
                    other = from;
                }
                else
                {
                    continue;
                }

                if (edge.Weight < bestWeight - 1e-9 ||
                    (Math.Abs(edge.Weight - bestWeight) < 1e-9 && other < bestOther))
                {
                    best = edge;
                    bestOther = other;
                    bestWeight = edge.Weight;
                }
            }

            if (best is null)
            {
                var next = Array.IndexOf(visited, false);
                if (next < 0)
                {
                    break;
                }

                visited[next] = true;
                steps.Add(AlgorithmStep.Create(
                    "Новая компонента связности",
                    $"Из дерева нет рёбер в непосещённые вершины — граф несвязный. Начинаем новую компоненту с {nodes[next].Name}.",
                    accentNodes: [nodes[next].Id],
                    successEdges: tree.Select(edge => edge.Id)));
                continue;
            }

            visited[bestOther] = true;
            tree.Add(best);
            total += best.Weight;

            steps.Add(AlgorithmStep.Create(
                $"Добавляем {AlgorithmHelpers.EdgeName(graph, best)} ({AlgorithmHelpers.W(best.Weight)})",
                $"Это минимальное ребро на границе дерева. Присоединяем {nodes[bestOther].Name}; " +
                $"рёбер: {tree.Count} из {nodes.Count - 1}, суммарный вес: {AlgorithmHelpers.W(total)}.",
                accentNodes: [best.FromId, best.ToId],
                successEdges: tree.Select(edge => edge.Id)));
        }

        return Finish(graph, steps, tree, total, "Прим");
    }

    private static AlgorithmResult Finish(
        GraphDocument graph,
        List<AlgorithmStep> steps,
        List<GraphEdge> tree,
        double total,
        string algorithmName)
    {
        var treeNodeIds = tree
            .SelectMany(edge => new[] { edge.FromId, edge.ToId })
            .Distinct()
            .ToHashSet();
        var isSpanning = tree.Count == graph.Nodes.Count - 1;
        var treeText = tree.Count == 0
            ? "дерево пусто"
            : string.Join(", ", tree.Select(edge => AlgorithmHelpers.EdgeName(graph, edge)));

        steps.Add(AlgorithmStep.Create(
            "Минимальное остовное дерево построено",
            $"{algorithmName}: вес дерева = {AlgorithmHelpers.W(total)}, рёбер = {tree.Count}. " +
            (isSpanning
                ? "Все вершины соединены, циклов нет. "
                : "Граф несвязный — получен минимальный остовный лес. ") +
            $"Состав: {treeText}.",
            successNodes: treeNodeIds,
            successEdges: tree.Select(edge => edge.Id),
            dimOthers: true));

        return new AlgorithmResult
        {
            Steps = steps,
            Summary = $"{algorithmName}: минимальный вес = {AlgorithmHelpers.W(total)}, рёбер = {tree.Count}.",
            Value = total,
            ResultEdges = tree.Select(edge => edge.Id).ToList(),
            ResultNodes = treeNodeIds.ToList(),
        };
    }

    private sealed class DisjointSet(int size)
    {
        private readonly int[] _parent = Enumerable.Range(0, size).ToArray();
        private readonly int[] _rank = new int[size];

        public int Find(int value)
        {
            if (_parent[value] != value)
            {
                _parent[value] = Find(_parent[value]);
            }

            return _parent[value];
        }

        public void Union(int left, int right)
        {
            var leftRoot = Find(left);
            var rightRoot = Find(right);
            if (leftRoot == rightRoot)
            {
                return;
            }

            if (_rank[leftRoot] < _rank[rightRoot])
            {
                _parent[leftRoot] = rightRoot;
            }
            else if (_rank[leftRoot] > _rank[rightRoot])
            {
                _parent[rightRoot] = leftRoot;
            }
            else
            {
                _parent[rightRoot] = leftRoot;
                _rank[leftRoot]++;
            }
        }
    }
}
