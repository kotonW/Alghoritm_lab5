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
                    componentNumber == 1 ? "BFS: начало обхода" : $"BFS: компонента связности №{componentNumber}",
                    componentNumber == 1
                        ? $"BFS обходит граф «слоями»: сначала стартовая вершина {componentStart.Name}, затем все её соседи, " +
                          "затем соседи соседей. Открытые вершины ждут в очереди: первой обрабатывается открытая раньше всех (FIFO). " +
                          "Номер открытия показан под вершиной; вес рёбер на порядок обхода не влияет."
                        : $"Остались непосещённые вершины — граф несвязный. Начинаем обход новой компоненты из {componentStart.Name}.",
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
                    $"Извлекаем {current.Name} из очереди",
                    $"Извлекаем {current.Name} и помечаем посещённой. Проверяем её соседей; уже открытые пропускаем. " +
                    $"В очереди осталось: {(queueAfter.Count == 0 ? "пусто" : AlgorithmHelpers.JoinNames(queueAfter))}.",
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
                        $"Открываем {other.Name}",
                        $"Ребро {current.Name}—{other.Name} ведёт в ещё не открытую вершину {other.Name}. " +
                        $"Записываем порядок открытия {discoveryOrder[other.Id]}, добавляем ребро в дерево обхода " +
                        $"и ставим {other.Name} в очередь: {AlgorithmHelpers.JoinNames(queueNow)}.",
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
        var isSpanning = order.Count == graph.Nodes.Count;
        steps.Add(AlgorithmStep.Create(
            "BFS завершён",
            $"Порядок открытия: {AlgorithmHelpers.JoinNames(orderNames)}. " +
            (isSpanning
                ? "Все вершины достижимы, рёбра образуют дерево обхода BFS: путь от старта до любой вершины содержит минимальное число рёбер. "
                : "Граф несвязный — получен лес обхода. ") +
            "Время работы — O(V + E).",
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

        steps.Add(AlgorithmStep.Create(
            "DFS: начало обхода",
            "DFS уходит вглубь по непосещённым соседям, а из тупика возвращается назад. " +
            $"Стек хранит текущий путь; начинаем со стартовой вершины {start.Name}.",
            accentNodes: [start.Id],
            dimOthers: true));

        while (true)
        {
            if (!visited.Contains(componentStart.Id))
            {
                if (componentNumber > 1)
                {
                    steps.Add(AlgorithmStep.Create(
                        $"DFS: компонента связности №{componentNumber}",
                        $"В графе остались непосещённые вершины — он несвязный. Начинаем новый обход из {componentStart.Name}.",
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
        var isSpanning = order.Count == graph.Nodes.Count;
        steps.Add(AlgorithmStep.Create(
            "DFS завершён",
            $"Порядок входа: {AlgorithmHelpers.JoinNames(orderNames)}. " +
            (isSpanning
                ? "Рёбра образуют дерево обхода DFS. DFS не гарантирует кратчайших путей. "
                : "Граф несвязный — получен лес обхода DFS. ") +
            "Время работы — O(V + E).",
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
                $"Посещаем {node.Name} — {order.Count}-ю вершину по счёту. Кладём её в стек: " +
                $"{AlgorithmHelpers.JoinNames(stack.Select(item => item.Name))}. Переходим к первому непосещённому соседу.",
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
                    $"Идём вглубь: {node.Name} → {other.Name}",
                    $"Спускаемся по ребру {node.Name}—{other.Name} в непосещённую вершину {other.Name}.",
                    accentNodes: [other.Id],
                    successNodes: visited,
                    accentEdges: [edge.Id],
                    successEdges: treeEdges,
                    nodeLabels: Labels(visitedOrder)));

                Visit(other);

                steps.Add(AlgorithmStep.Create(
                    $"Возврат из {other.Name} в {node.Name}",
                    $"У {other.Name} не осталось непосещённых соседей — возвращаемся в {node.Name}. " +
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
