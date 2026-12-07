using Alghoritm_lab5.Core.Models;

namespace Alghoritm_lab5.Core.Algorithms;

public enum TraversalKind
{
    BreadthFirst,
    DepthFirst,
}

/// <summary>Обход графа в ширину и в глубину с пошаговой трассировкой.</summary>
public static class TraversalAlgorithms
{
    public static AlgorithmResult Run(GraphDocument graph, Guid startId, TraversalKind kind)
    {
        if (graph.Nodes.Count == 0)
        {
            return AlgorithmResult.Error("Граф пуст: добавьте хотя бы одну вершину.");
        }

        if (graph.FindNode(startId) is null)
        {
            return AlgorithmResult.Error("Стартовая вершина не найдена.");
        }

        return kind == TraversalKind.BreadthFirst
            ? BreadthFirst(graph, startId)
            : DepthFirst(graph, startId);
    }

    private static AlgorithmResult BreadthFirst(GraphDocument graph, Guid startId)
    {
        var steps = new List<AlgorithmStep>();
        var visited = new HashSet<Guid>();
        var discovered = new HashSet<Guid>();
        var discoveryOrder = new Dictionary<Guid, int>();
        var treeEdges = new HashSet<Guid>();
        var order = new List<Guid>();
        var queue = new Queue<GraphNode>();
        var start = graph.FindNode(startId)!;

        var componentNumber = 1;
        var componentStart = start;

        while (true)
        {
            if (!discovered.Contains(componentStart.Id))
            {
                discovered.Add(componentStart.Id);
                discoveryOrder[componentStart.Id] = discoveryOrder.Count + 1;
                queue.Enqueue(componentStart);

                steps.Add(AlgorithmStep.Create(
                    componentNumber == 1 ? "Инициализация BFS" : $"Компонента связности №{componentNumber}",
                    componentNumber == 1
                        ? $"Стартовая вершина {componentStart.Name} помещена в очередь. Вес рёбер на порядок обхода не влияет, но отображается на графе."
                        : $"Вершина {componentStart.Name} ещё не посещена — начинаем обход новой компоненты связности.",
                    accentNodes: [componentStart.Id],
                    nodeLabels: Labels(discoveryOrder),
                    dimOthers: true));
            }

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                visited.Add(current.Id);
                order.Add(current.Id);

                var queueAfter = queue.Select(node => node.Name).ToList();
                steps.Add(AlgorithmStep.Create(
                    $"Извлекаем {current.Name}",
                    $"Вершина {current.Name} извлечена из очереди и считается посещённой. " +
                    $"Очередь после извлечения: {(queueAfter.Count == 0 ? "пуста" : AlgorithmHelpers.JoinNames(queueAfter))}.",
                    accentNodes: [current.Id],
                    successNodes: visited,
                    warningNodes: queue.Select(node => node.Id),
                    successEdges: treeEdges,
                    nodeLabels: Labels(discoveryOrder)));

                foreach (var (edge, other) in AlgorithmHelpers.OrderedNeighbours(graph, current))
                {
                    if (discovered.Contains(other.Id))
                    {
                        continue;
                    }

                    discovered.Add(other.Id);
                    discoveryOrder[other.Id] = discoveryOrder.Count + 1;
                    treeEdges.Add(edge.Id);
                    queue.Enqueue(other);

                    var queueNow = queue.Select(node => node.Name).ToList();
                    steps.Add(AlgorithmStep.Create(
                        $"Обнаружена {other.Name}",
                        $"Из {current.Name} по ребру {current.Name}—{other.Name} (вес {AlgorithmHelpers.W(edge.Weight)}) " +
                        $"достигнута вершина {other.Name}. Она добавлена в очередь: {AlgorithmHelpers.JoinNames(queueNow)}.",
                        accentNodes: [other.Id],
                        successNodes: visited,
                        warningNodes: queue.Select(node => node.Id),
                        accentEdges: [edge.Id],
                        successEdges: treeEdges,
                        nodeLabels: Labels(discoveryOrder)));
                }
            }

            var next = graph.Nodes.FirstOrDefault(node => !discovered.Contains(node.Id));
            if (next is null)
            {
                break;
            }

            componentNumber++;
            componentStart = next;
        }

        var orderNames = order.Select(id => graph.FindNode(id)?.Name ?? "?").ToList();
        steps.Add(AlgorithmStep.Create(
            "Обход завершён",
            $"BFS посетил {order.Count} вершин(ы). Порядок обхода: {AlgorithmHelpers.JoinNames(orderNames)}.",
            successNodes: order,
            successEdges: treeEdges,
            nodeLabels: Labels(discoveryOrder),
            dimOthers: true));

        return new AlgorithmResult
        {
            Steps = steps,
            Summary = $"BFS: {AlgorithmHelpers.JoinNames(orderNames)}",
            ResultNodes = order,
            ResultEdges = treeEdges.ToList(),
        };
    }

    private static AlgorithmResult DepthFirst(GraphDocument graph, Guid startId)
    {
        var steps = new List<AlgorithmStep>();
        var visited = new HashSet<Guid>();
        var order = new List<Guid>();
        var visitedOrder = new Dictionary<Guid, int>();
        var treeEdges = new HashSet<Guid>();
        var stack = new List<GraphNode>();
        var start = graph.FindNode(startId)!;

        var componentNumber = 1;
        var componentStart = start;

        while (true)
        {
            if (!visited.Contains(componentStart.Id))
            {
                if (componentNumber > 1)
                {
                    steps.Add(AlgorithmStep.Create(
                        $"Компонента связности №{componentNumber}",
                        $"Все вершины предыдущей компоненты обработаны. Начинаем DFS из вершины {componentStart.Name}.",
                        accentNodes: [componentStart.Id],
                        nodeLabels: Labels(visitedOrder),
                        dimOthers: true));
                }

                Visit(componentStart);
            }

            var next = graph.Nodes.FirstOrDefault(node => !visited.Contains(node.Id));
            if (next is null)
            {
                break;
            }

            componentNumber++;
            componentStart = next;
        }

        var orderNames = order.Select(id => graph.FindNode(id)?.Name ?? "?").ToList();
        steps.Add(AlgorithmStep.Create(
            "Обход завершён",
            $"DFS посетил {order.Count} вершин(ы). Порядок обхода: {AlgorithmHelpers.JoinNames(orderNames)}. " +
            "Возвраты по стеку показаны отдельными шагами.",
            successNodes: order,
            successEdges: treeEdges,
            nodeLabels: Labels(visitedOrder),
            dimOthers: true));

        return new AlgorithmResult
        {
            Steps = steps,
            Summary = $"DFS: {AlgorithmHelpers.JoinNames(orderNames)}",
            ResultNodes = order,
            ResultEdges = treeEdges.ToList(),
        };

        void Visit(GraphNode node)
        {
            visited.Add(node.Id);
            order.Add(node.Id);
            visitedOrder[node.Id] = order.Count;
            stack.Add(node);

            steps.Add(AlgorithmStep.Create(
                $"Входим в {node.Name}",
                $"Вершина {node.Name} посещена (порядок {order.Count}). Стек обхода: " +
                $"{AlgorithmHelpers.JoinNames(stack.Select(item => item.Name))}.",
                accentNodes: [node.Id],
                successNodes: visited,
                successEdges: treeEdges,
                nodeLabels: Labels(visitedOrder)));

            foreach (var (edge, other) in AlgorithmHelpers.OrderedNeighbours(graph, node))
            {
                if (visited.Contains(other.Id))
                {
                    continue;
                }

                treeEdges.Add(edge.Id);
                steps.Add(AlgorithmStep.Create(
                    $"Переход {node.Name} → {other.Name}",
                    $"Идём по ребру {node.Name}—{other.Name} (вес {AlgorithmHelpers.W(edge.Weight)}) в ещё не посещённую вершину {other.Name}.",
                    accentNodes: [other.Id],
                    successNodes: visited,
                    accentEdges: [edge.Id],
                    successEdges: treeEdges,
                    nodeLabels: Labels(visitedOrder)));

                Visit(other);

                steps.Add(AlgorithmStep.Create(
                    $"Возврат из {other.Name}",
                    $"Вершина {other.Name} полностью обработана, возвращаемся в {node.Name}. " +
                    $"Стек: {AlgorithmHelpers.JoinNames(stack.Select(item => item.Name))}.",
                    accentNodes: [node.Id],
                    successNodes: visited,
                    successEdges: treeEdges,
                    nodeLabels: Labels(visitedOrder)));
            }

            stack.RemoveAt(stack.Count - 1);
        }
    }

    private static Dictionary<Guid, string> Labels(IReadOnlyDictionary<Guid, int> order) =>
        order.ToDictionary(pair => pair.Key, pair => pair.Value.ToString());
}
