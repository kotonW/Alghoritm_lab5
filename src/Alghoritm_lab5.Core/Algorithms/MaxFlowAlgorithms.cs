using Alghoritm_lab5.Core.Models;

namespace Alghoritm_lab5.Core.Algorithms;

/// <summary>Поиск максимального потока методом Форда-Фалкерсона (поиск увеличивающего пути в остаточной сети в глубину).</summary>
public static class MaxFlowAlgorithms
{
    private const double Epsilon = 1e-9;

    public static AlgorithmResult Run(GraphDocument graph, Guid sourceId, Guid sinkId)
    {
        if (graph.Nodes.Count == 0)
        {
            return AlgorithmResult.Error("Транспортная сеть пуста.");
        }

        if (sourceId == sinkId)
        {
            return AlgorithmResult.Error("Исток и сток должны быть разными вершинами.");
        }

        var source = graph.FindNode(sourceId);
        var sink = graph.FindNode(sinkId);
        if (source is null || sink is null)
        {
            return AlgorithmResult.Error("Не выбраны исток и сток.");
        }

        if (graph.Edges.Any(edge => edge.Weight < 0))
        {
            return AlgorithmResult.Error("Пропускные способности не могут быть отрицательными.");
        }

        var nodes = graph.Nodes.ToList();
        var index = nodes.Select((node, i) => (node.Id, i)).ToDictionary(pair => pair.Id, pair => pair.i);
        var network = new ResidualNetwork(nodes.Count);
        var capacities = graph.Edges.ToDictionary(edge => edge.Id, edge => edge.Weight);
        var flows = graph.Edges.ToDictionary(edge => edge.Id, _ => 0.0);

        foreach (var edge in graph.Edges)
        {
            if (edge.FromId == edge.ToId || !index.TryGetValue(edge.FromId, out var from) ||
                !index.TryGetValue(edge.ToId, out var to))
            {
                continue;
            }

            network.AddArc(from, to, edge.Weight, edge.Id, isForward: true);

            if (!graph.IsDirected)
            {
                // Неориентированное ребро в транспортной сети рассматриваем как две дуги.
                network.AddArc(to, from, edge.Weight, edge.Id, isForward: true);
            }
        }

        var steps = new List<AlgorithmStep>();
        var sourceLabel = new Dictionary<Guid, string> { [sourceId] = "исток", [sinkId] = "сток" };
        var totalFlow = 0.0;
        var iteration = 1;

        steps.Add(AlgorithmStep.Create(
            "Форд-Фалкерсон: подготовка",
            "Представьте транспортную сеть как трубы с ограниченной пропускной способностью. Исток - начало сети, " +
            "сток - её конец. Сейчас поток везде нулевой, поэтому подписи на рёбрах показывают " +
            "«поток / пропускная способность». На каждом шаге ищем путь из истока в сток, где ещё есть свободное место, " +
            "и добавляем столько, сколько позволяет самая узкая труба. Если раньше поток пошёл неудачно, его можно отменить. " +
            "Путь ищется в глубину: идём вперёд, пока есть свободное ребро, а из тупика возвращаемся назад.",
            accentNodes: [sourceId, sinkId],
            nodeLabels: sourceLabel,
            edgeLabels: FlowLabels(graph, flows, capacities),
            dimOthers: true));

        while (true)
        {
            if (iteration > 10_000)
            {
                return AlgorithmResult.Error("Превышено допустимое число итераций алгоритма.");
            }

            steps.Add(AlgorithmStep.Create(
                $"Итерация {iteration}: ищем путь для добавления потока",
                $"Смотрим, можно ли ещё провести что-то из истока «{source.Name}» в сток «{sink.Name}». " +
                $"Текущий поток: {AlgorithmHelpers.W(totalFlow)}.",
                accentNodes: [sourceId, sinkId],
                nodeLabels: sourceLabel,
                edgeLabels: FlowLabels(graph, flows, capacities)));

            var path = network.FindPath(index[sourceId], index[sinkId]);
            if (path is null)
            {
                steps.Add(AlgorithmStep.Create(
                    "Путь для добавления потока не найден",
                    $"Из истока «{source.Name}» больше нельзя добраться до стока «{sink.Name}» по рёбрам, " +
                    "где ещё есть свободное место. Значит, добавить поток некуда.",
                    accentNodes: [sourceId],
                    nodeLabels: sourceLabel,
                    edgeLabels: FlowLabels(graph, flows, capacities),
                    dimOthers: true));
                break;
            }

            var bottleneck = path.Min(arc => arc.Residual);
            if (bottleneck <= Epsilon)
            {
                break;
            }

            var pathNodeIds = network.GetPathNodeIds(index[sourceId], path)
                .Select(i => nodes[i].Id)
                .ToList();
            var pathEdgeIds = path
                .Where(arc => arc.EdgeId.HasValue)
                .Select(arc => arc.EdgeId!.Value)
                .Distinct()
                .ToList();
            var pathText = string.Join(" → ", pathNodeIds.Select(id => graph.FindNode(id)?.Name ?? "?"));

            steps.Add(AlgorithmStep.Create(
                "Найден путь для добавления потока",
                $"Путь: {pathText}. Свободное место на его рёбрах: " +
                string.Join(", ", path.Select(arc =>
                    $"{nodes[arc.FromNode].Name}→{nodes[arc.ToNode].Name}: {AlgorithmHelpers.W(arc.Residual)}")) +
                $". Самое узкое место - {AlgorithmHelpers.W(bottleneck)}: только столько можно добавить на весь путь, " +
                "больше не пропустит одна из труб." +
                (path.Any(arc => !arc.IsForward)
                    ? " На пути есть встречные участки: поток по ним не добавляется, а уменьшается, чтобы исправить прежнее решение."
                    : string.Empty),
                accentNodes: pathNodeIds,
                accentEdges: pathEdgeIds,
                nodeLabels: sourceLabel,
                edgeLabels: FlowLabels(graph, flows, capacities)));

            foreach (var arc in path)
            {
                arc.Residual -= bottleneck;
                arc.Reverse.Residual += bottleneck;

                if (arc.EdgeId is Guid edgeId)
                {
                    flows[edgeId] = flows.GetValueOrDefault(edgeId) +
                                    (arc.IsForward ? bottleneck : -bottleneck);
                }
            }

            totalFlow += bottleneck;

            steps.Add(AlgorithmStep.Create(
                $"Поток увеличен на {AlgorithmHelpers.W(bottleneck)}",
                $"Поток по пути вырос на {AlgorithmHelpers.W(bottleneck)}. На прямых рёбрах пути свободного места " +
                "стало меньше, а на встречных появилась возможность отменить часть старого потока. " +
                $"Суммарный поток: {AlgorithmHelpers.W(totalFlow)}.",
                accentNodes: pathNodeIds,
                successNodes: [sourceId, sinkId],
                accentEdges: pathEdgeIds,
                nodeLabels: sourceLabel,
                edgeLabels: FlowLabels(graph, flows, capacities)));

            iteration++;
        }

        var reachable = network.ReachableFrom(index[sourceId]);
        var cutEdges = graph.Edges
            .Where(edge =>
                index.TryGetValue(edge.FromId, out var from) &&
                index.TryGetValue(edge.ToId, out var to) &&
                reachable[from] && !reachable[to])
            .ToList();

        var cutText = cutEdges.Count == 0
            ? "разрез не содержит рёбер"
            : string.Join(", ", cutEdges.Select(edge =>
                $"{AlgorithmHelpers.EdgeName(graph, edge)} ({AlgorithmHelpers.W(edge.Weight)})"));

        steps.Add(AlgorithmStep.Create(
            "Максимальный поток найден",
            $"Максимальный поток равен {AlgorithmHelpers.W(totalFlow)}. Посмотрим, куда ещё можно добраться " +
            "из истока по рёбрам со свободным местом. Эти вершины образуют одну часть сети, остальные - другую. " +
            $"Рёбра на границе между ними - минимальный разрез, то есть самое узкое место всей сети: {cutText}. " +
            "Через него проходит весь поток, поэтому его пропускная способность равна максимальному потоку.",
            successNodes: Enumerable.Range(0, nodes.Count)
                .Where(i => reachable[i])
                .Select(i => nodes[i].Id),
            warningEdges: cutEdges.Select(edge => edge.Id),
            nodeLabels: sourceLabel,
            edgeLabels: FlowLabels(graph, flows, capacities),
            dimOthers: true));

        return new AlgorithmResult
        {
            Steps = steps,
            Summary = $"Максимальный поток = {AlgorithmHelpers.W(totalFlow)}. Минимальный разрез: {cutText}.",
            Value = totalFlow,
            EdgeValues = flows,
            ResultEdges = cutEdges.Select(edge => edge.Id).ToList(),
            ResultNodes = nodes.Where((_, i) => reachable[i]).Select(node => node.Id).ToList(),
        };
    }

    private static Dictionary<Guid, string> FlowLabels(
        GraphDocument graph,
        IReadOnlyDictionary<Guid, double> flows,
        IReadOnlyDictionary<Guid, double> capacities) =>
        graph.Edges.ToDictionary(
            edge => edge.Id,
            edge => $"{AlgorithmHelpers.W(flows.GetValueOrDefault(edge.Id))} / " +
                    $"{AlgorithmHelpers.W(capacities.GetValueOrDefault(edge.Id))}");

    private sealed class Arc
    {
        public required int FromNode { get; init; }

        public required int ToNode { get; init; }

        public double Residual { get; set; }

        public Arc Reverse { get; set; } = null!;

        public Guid? EdgeId { get; init; }

        public bool IsForward { get; init; }
    }

    private sealed class ResidualNetwork(int nodeCount)
    {
        private readonly List<Arc>[] _adjacency =
            Enumerable.Range(0, nodeCount).Select(_ => new List<Arc>()).ToArray();

        public void AddArc(int from, int to, double capacity, Guid edgeId, bool isForward)
        {
            var forward = new Arc
            {
                FromNode = from,
                ToNode = to,
                Residual = capacity,
                EdgeId = edgeId,
                IsForward = isForward,
            };
            var backward = new Arc
            {
                FromNode = to,
                ToNode = from,
                Residual = 0,
                EdgeId = edgeId,
                IsForward = false,
            };

            forward.Reverse = backward;
            backward.Reverse = forward;

            _adjacency[from].Add(forward);
            _adjacency[to].Add(backward);
        }

        public List<Arc>? FindPath(int source, int sink)
        {
            var parentNode = Enumerable.Repeat(-1, _adjacency.Length).ToArray();
            var parentArc = new Arc?[_adjacency.Length];
            var visited = new bool[_adjacency.Length];
            var stack = new Stack<int>();
            visited[source] = true;
            stack.Push(source);

            while (stack.Count > 0)
            {
                var current = stack.Peek();
                if (current == sink)
                {
                    break;
                }

                var advanced = false;
                foreach (var arc in _adjacency[current])
                {
                    if (arc.Residual <= Epsilon || visited[arc.ToNode])
                    {
                        continue;
                    }

                    visited[arc.ToNode] = true;
                    parentNode[arc.ToNode] = current;
                    parentArc[arc.ToNode] = arc;
                    stack.Push(arc.ToNode);
                    advanced = true;
                    break;
                }

                if (!advanced)
                {
                    stack.Pop();
                }
            }

            if (!visited[sink])
            {
                return null;
            }

            var path = new List<Arc>();
            var node = sink;
            while (node != source)
            {
                var arc = parentArc[node] ?? throw new InvalidOperationException("Некорректный путь в остаточной сети.");
                path.Add(arc);
                node = parentNode[node];
            }

            path.Reverse();
            return path;
        }

        public IEnumerable<int> GetPathNodeIds(int source, IReadOnlyList<Arc> path)
        {
            yield return source;
            foreach (var arc in path)
            {
                yield return arc.ToNode;
            }
        }

        public bool[] ReachableFrom(int source)
        {
            var visited = new bool[_adjacency.Length];
            var queue = new Queue<int>();
            visited[source] = true;
            queue.Enqueue(source);

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                foreach (var arc in _adjacency[current])
                {
                    if (arc.Residual <= Epsilon || visited[arc.ToNode])
                    {
                        continue;
                    }

                    visited[arc.ToNode] = true;
                    queue.Enqueue(arc.ToNode);
                }
            }

            return visited;
        }
    }
}
