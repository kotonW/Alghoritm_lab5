using Alghoritm_lab5.Core.Models;

namespace Alghoritm_lab5.Core.Algorithms;

/// <summary>Поиск кратчайшего пути между двумя вершинами алгоритмом Дейкстры.</summary>
public static class ShortestPathAlgorithms
{
    public static AlgorithmResult Run(GraphDocument graph, Guid sourceId, Guid targetId)
    {
        if (graph.Nodes.Count == 0)
        {
            return AlgorithmResult.Error("Граф пуст.");
        }

        var source = graph.FindNode(sourceId);
        var target = graph.FindNode(targetId);
        if (source is null || target is null)
        {
            return AlgorithmResult.Error("Не выбраны начальная и конечная вершины.");
        }

        if (graph.Edges.Any(edge => edge.Weight < 0))
        {
            return AlgorithmResult.Error("Алгоритм Дейкстры требует неотрицательных весов рёбер.");
        }

        var steps = new List<AlgorithmStep>();
        var distances = graph.Nodes.ToDictionary(node => node.Id, _ => double.PositiveInfinity);
        var previous = new Dictionary<Guid, Guid?>();
        var previousEdge = new Dictionary<Guid, Guid>();
        var settled = new HashSet<Guid>();
        distances[sourceId] = 0;

        steps.Add(AlgorithmStep.Create(
            "Дейкстра: подготовка",
            $"Алгоритм ищет кратчайшие пути от {source.Name} до всех вершин. d[v] — текущее лучшее расстояние: " +
            "у старта 0, у остальных ∞. На каждом шаге фиксируется вершина с минимальным d — более короткий путь " +
            "к ней уже не найдётся, — после чего пересчитываются расстояния её соседей. Веса рёбер должны быть неотрицательными.",
            accentNodes: [sourceId],
            nodeLabels: DistanceLabels(graph, distances),
            dimOthers: true));

        while (true)
        {
            var current = graph.Nodes
                .Where(node => !settled.Contains(node.Id))
                .OrderBy(node => distances[node.Id])
                .ThenBy(node => node.Name, StringComparer.CurrentCultureIgnoreCase)
                .FirstOrDefault();

            if (current is null || double.IsPositiveInfinity(distances[current.Id]))
            {
                break;
            }

            settled.Add(current.Id);

            steps.Add(AlgorithmStep.Create(
                $"Выбираем {current.Name}: d = {AlgorithmHelpers.W(distances[current.Id])}" +
                (current.Id == targetId ? " (цель)" : string.Empty),
                $"Минимальное d среди незафиксированных — у {current.Name}. Фиксируем её. " +
                (current.Id == targetId
                    ? "Цель достигнута, поиск завершён."
                    : "Пересчитываем расстояния её соседей."),
                accentNodes: [current.Id],
                successNodes: settled,
                nodeLabels: DistanceLabels(graph, distances)));

            if (current.Id == targetId)
            {
                break;
            }

            foreach (var (edge, other) in AlgorithmHelpers.OrderedNeighbours(graph, current))
            {
                if (settled.Contains(other.Id))
                {
                    continue;
                }

                var candidate = distances[current.Id] + edge.Weight;
                if (candidate < distances[other.Id] - 1e-9)
                {
                    var old = distances[other.Id];
                    distances[other.Id] = candidate;
                    previous[other.Id] = current.Id;
                    previousEdge[other.Id] = edge.Id;

                    steps.Add(AlgorithmStep.Create(
                        $"Улучшаем путь в {other.Name}: {(double.IsPositiveInfinity(old) ? "∞" : AlgorithmHelpers.W(old))} → {AlgorithmHelpers.W(candidate)}",
                        $"Через {current.Name} до {other.Name}: {AlgorithmHelpers.W(distances[current.Id])} + " +
                        $"{AlgorithmHelpers.W(edge.Weight)} = {AlgorithmHelpers.W(candidate)}. " +
                        $"Это меньше текущего d = {(double.IsPositiveInfinity(old) ? "∞" : AlgorithmHelpers.W(old))} — " +
                        $"обновляем расстояние и предшественника ({current.Name}).",
                        accentNodes: [other.Id],
                        successNodes: settled,
                        accentEdges: [edge.Id],
                        nodeLabels: DistanceLabels(graph, distances)));
                }
                else
                {
                    steps.Add(AlgorithmStep.Create(
                        $"Проверяем {current.Name} → {other.Name}: без улучшения",
                        $"Через {current.Name} вышло бы {AlgorithmHelpers.W(candidate)}, а текущее d = " +
                        $"{AlgorithmHelpers.W(distances[other.Id])} не больше. Оставляем прежнее значение.",
                        accentNodes: [current.Id],
                        successNodes: settled,
                        warningEdges: [edge.Id],
                        nodeLabels: DistanceLabels(graph, distances)));
                }
            }
        }

        if (double.IsPositiveInfinity(distances[targetId]))
        {
            steps.Add(AlgorithmStep.Create(
                "Путь не существует",
                $"Достижимые из {source.Name} вершины закончились, а {target.Name} осталась с d = ∞. Пути между ними нет.",
                warningNodes: [targetId],
                successNodes: settled,
                nodeLabels: DistanceLabels(graph, distances),
                dimOthers: true));

            return new AlgorithmResult
            {
                Steps = steps,
                Summary = $"Путь из {source.Name} в {target.Name} не существует.",
            };
        }

        var path = new List<Guid>();
        var pathEdges = new List<Guid>();
        Guid? cursor = targetId;
        while (cursor is not null)
        {
            path.Add(cursor.Value);
            if (cursor.Value != sourceId)
            {
                pathEdges.Add(previousEdge[cursor.Value]);
                cursor = previous[cursor.Value];
            }
            else
            {
                cursor = null;
            }
        }

        path.Reverse();
        pathEdges.Reverse();
        var pathNames = path.Select(id => graph.FindNode(id)?.Name ?? "?").ToList();
        var pathText = string.Join(" → ", pathNames);

        steps.Add(AlgorithmStep.Create(
            "Кратчайший путь найден",
            $"Восстанавливаем путь по предшественникам: {pathText}. " +
            $"Длина = {AlgorithmHelpers.W(distances[targetId])}.",
            successNodes: path,
            successEdges: pathEdges,
            nodeLabels: DistanceLabels(graph, distances),
            dimOthers: true));

        return new AlgorithmResult
        {
            Steps = steps,
            Summary = $"Кратчайший путь {source.Name} → {target.Name}: {pathText}, длина {AlgorithmHelpers.W(distances[targetId])}.",
            Value = distances[targetId],
            ResultNodes = path,
            ResultEdges = pathEdges,
        };
    }

    private static Dictionary<Guid, string> DistanceLabels(
        GraphDocument graph,
        IReadOnlyDictionary<Guid, double> distances) =>
        graph.Nodes.ToDictionary(
            node => node.Id,
            node => double.IsPositiveInfinity(distances.GetValueOrDefault(node.Id))
                ? "∞"
                : AlgorithmHelpers.W(distances.GetValueOrDefault(node.Id)));
}
