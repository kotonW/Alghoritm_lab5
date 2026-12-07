using System.Globalization;
using System.Text;
using Alghoritm_lab5.Core.Models;

namespace Alghoritm_lab5.Core.Serialization;

public enum MatrixKind
{
    Adjacency,
    Incidence,
}

public sealed class MatrixTable
{
    public required string Title { get; init; }

    public required IReadOnlyList<string> ColumnHeaders { get; init; }

    public required IReadOnlyList<IReadOnlyList<string>> Rows { get; init; }

    /// <summary>Первый столбец содержит имена строк (вершины или рёбра).</summary>
    public required IReadOnlyList<string> RowHeaders { get; init; }
}

/// <summary>Построение, просмотр и импорт матриц смежности/инцидентности.</summary>
public static class GraphMatrix
{
    public static MatrixTable Build(GraphDocument graph, MatrixKind kind) =>
        kind == MatrixKind.Adjacency ? BuildAdjacency(graph) : BuildIncidence(graph);

    public static MatrixTable BuildAdjacency(GraphDocument graph)
    {
        var nodes = graph.Nodes.ToList();
        var index = nodes.Select((node, i) => (node.Id, i)).ToDictionary(pair => pair.Id, pair => pair.i);
        var values = new double[nodes.Count, nodes.Count];

        foreach (var edge in graph.Edges)
        {
            if (!index.TryGetValue(edge.FromId, out var from) ||
                !index.TryGetValue(edge.ToId, out var to))
            {
                continue;
            }

            values[from, to] = edge.Weight;
            if (!graph.IsDirected)
            {
                values[to, from] = edge.Weight;
            }
        }

        var rows = new List<IReadOnlyList<string>>();
        for (var i = 0; i < nodes.Count; i++)
        {
            var row = new List<string>();
            for (var j = 0; j < nodes.Count; j++)
            {
                row.Add(FormatNumber(values[i, j]));
            }

            rows.Add(row);
        }

        return new MatrixTable
        {
            Title = graph.IsDirected ? "Матрица смежности (ориентированный граф)" : "Матрица смежности",
            ColumnHeaders = nodes.Select(node => node.Name).ToList(),
            RowHeaders = nodes.Select(node => node.Name).ToList(),
            Rows = rows,
        };
    }

    public static MatrixTable BuildIncidence(GraphDocument graph)
    {
        var nodes = graph.Nodes.ToList();
        var index = nodes.Select((node, i) => (node.Id, i)).ToDictionary(pair => pair.Id, pair => pair.i);
        var edges = graph.Edges
            .Where(edge => index.ContainsKey(edge.FromId) && index.ContainsKey(edge.ToId))
            .ToList();
        var rows = new List<IReadOnlyList<string>>();
        var rowHeaders = new List<string>();

        for (var rowIndex = 0; rowIndex < edges.Count; rowIndex++)
        {
            var edge = edges[rowIndex];
            var values = Enumerable.Repeat("0", nodes.Count).ToList();
            var from = index[edge.FromId];
            var to = index[edge.ToId];

            values[from] = "-1";
            values[to] = "1";

            var directedMark = graph.IsDirected ? "→" : "—";
            rowHeaders.Add(
                $"e{rowIndex + 1}: {AlgorithmName(graph, edge.FromId)}{directedMark}{AlgorithmName(graph, edge.ToId)} " +
                $"({FormatNumber(edge.Weight)})");
            rows.Add(values);
        }

        return new MatrixTable
        {
            Title = graph.IsDirected
                ? "Матрица инцидентности (ориентированный граф)"
                : "Матрица инцидентности",
            ColumnHeaders = nodes.Select(node => node.Name).ToList(),
            RowHeaders = rowHeaders,
            Rows = rows,
        };
    }

    public static string ToCsv(MatrixTable table)
    {
        var builder = new StringBuilder();
        builder.Append(Escape("Вершина"));
        foreach (var header in table.ColumnHeaders)
        {
            builder.Append(';').Append(Escape(header));
        }

        builder.AppendLine();

        for (var i = 0; i < table.Rows.Count; i++)
        {
            builder.Append(Escape(table.RowHeaders[i]));
            foreach (var value in table.Rows[i])
            {
                builder.Append(';').Append(Escape(value));
            }

            builder.AppendLine();
        }

        return builder.ToString();
    }

    public static string ToDisplayText(MatrixTable table)
    {
        var widths = new int[table.ColumnHeaders.Count + 1];
        for (var column = 0; column <= table.ColumnHeaders.Count; column++)
        {
            widths[column] = 1;
            if (column == 0)
            {
                foreach (var header in table.RowHeaders)
                {
                    widths[column] = Math.Max(widths[column], header.Length);
                }
            }
            else
            {
                foreach (var row in table.Rows)
                {
                    widths[column] = Math.Max(widths[column], row[column - 1].Length);
                }
            }
        }

        var builder = new StringBuilder();
        builder.Append(' ', widths[0] + 2);
        for (var column = 0; column < table.ColumnHeaders.Count; column++)
        {
            builder.Append(table.ColumnHeaders[column].PadLeft(widths[column + 1] + 2));
        }

        builder.AppendLine();
        builder.AppendLine(new string('─', Math.Max(8, builder.Length)));

        for (var i = 0; i < table.Rows.Count; i++)
        {
            builder.Append(table.RowHeaders[i].PadRight(widths[0] + 2));
            for (var column = 0; column < table.Rows[i].Count; column++)
            {
                builder.Append(table.Rows[i][column].PadLeft(widths[column + 1] + 2));
            }

            builder.AppendLine();
        }

        return builder.ToString();
    }

    /// <summary>
    /// Импорт матрицы смежности из CSV/TSV. Первая строка — имена вершин,
    /// первый столбец — те же имена, значение 0 или пустая ячейка означает отсутствие ребра.
    /// </summary>
    public static GraphDocument ParseAdjacencyCsv(string csv, bool directed)
    {
        var lines = csv
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n')
            .Select(line => line.Trim())
            .Where(line => line.Length > 0)
            .ToList();

        if (lines.Count < 2)
        {
            throw new FormatException("CSV-файл должен содержать строку заголовков и хотя бы одну строку матрицы.");
        }

        var delimiter = DetectDelimiter(lines[0]);
        var header = SplitLine(lines[0], delimiter);
        if (header.Count < 2)
        {
            throw new FormatException("В строке заголовков не найдены имена вершин.");
        }

        var names = header.Skip(1).Select(value => value.Trim()).ToList();
        if (names.Any(string.IsNullOrWhiteSpace))
        {
            throw new FormatException("Имена вершин не могут быть пустыми.");
        }

        if (names.Distinct(StringComparer.CurrentCultureIgnoreCase).Count() != names.Count)
        {
            throw new FormatException("Имена вершин в заголовке повторяются.");
        }

        var weights = new List<List<string>>();
        foreach (var line in lines.Skip(1))
        {
            var cells = SplitLine(line, delimiter);
            if (cells.Count < names.Count + 1)
            {
                throw new FormatException(
                    $"Строка «{line}» содержит {cells.Count - 1} значений, ожидалось {names.Count}.");
            }

            weights.Add(cells.Skip(1).Take(names.Count).Select(value => value.Trim()).ToList());
        }

        if (weights.Count != names.Count)
        {
            throw new FormatException(
                $"Количество строк матрицы ({weights.Count}) не совпадает с количеством вершин ({names.Count}).");
        }

        var graph = new GraphDocument
        {
            Name = "Граф из CSV",
            IsDirected = directed,
        };

        var positions = CircularLayout(names.Count);
        for (var i = 0; i < names.Count; i++)
        {
            graph.AddNode(names[i], positions[i].X, positions[i].Y);
        }

        for (var i = 0; i < names.Count; i++)
        {
            for (var j = 0; j < names.Count; j++)
            {
                var text = weights[i][j];
                if (string.IsNullOrWhiteSpace(text) || text is "0" or "-" or "—")
                {
                    continue;
                }

                if (!TryParseNumber(text, out var weight))
                {
                    throw new FormatException($"Не удалось разобрать значение «{text}» в строке {i + 2}.");
                }

                if (Math.Abs(weight) < 1e-12)
                {
                    continue;
                }

                graph.AddEdge(graph.Nodes[i].Id, graph.Nodes[j].Id, weight);
            }
        }

        return graph;
    }

    private static (double X, double Y)[] CircularLayout(int count)
    {
        const double centerX = 480;
        const double centerY = 310;
        var radius = Math.Clamp(150 + count * 8, 150, 280);
        var result = new (double, double)[count];

        for (var i = 0; i < count; i++)
        {
            var angle = -Math.PI / 2 + 2 * Math.PI * i / Math.Max(1, count);
            result[i] = (centerX + radius * Math.Cos(angle), centerY + radius * Math.Sin(angle));
        }

        return result;
    }

    private static char DetectDelimiter(string line)
    {
        if (line.Contains(';', StringComparison.Ordinal))
        {
            return ';';
        }

        if (line.Contains(',', StringComparison.Ordinal))
        {
            return ',';
        }

        return line.Contains('\t', StringComparison.Ordinal) ? '\t' : ' ';
    }

    private static List<string> SplitLine(string line, char delimiter)
    {
        var values = new List<string>();
        var builder = new StringBuilder();
        var quoted = false;

        for (var i = 0; i < line.Length; i++)
        {
            var character = line[i];
            if (character == '"')
            {
                if (quoted && i + 1 < line.Length && line[i + 1] == '"')
                {
                    builder.Append('"');
                    i++;
                }
                else
                {
                    quoted = !quoted;
                }
            }
            else if (character == delimiter && !quoted)
            {
                values.Add(builder.ToString());
                builder.Clear();
            }
            else
            {
                builder.Append(character);
            }
        }

        values.Add(builder.ToString());
        return values;
    }

    private static string Escape(string value) =>
        value.Contains(';', StringComparison.Ordinal) ||
        value.Contains('"', StringComparison.Ordinal) ||
        value.Contains('\n', StringComparison.Ordinal)
            ? $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\""
            : value;

    private static string FormatNumber(double value) =>
        Math.Abs(value) < 1e-12 ? "0" : value.ToString("0.###", CultureInfo.InvariantCulture);

    private static bool TryParseNumber(string text, out double value) =>
        double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value) ||
        double.TryParse(text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out value);

    private static string AlgorithmName(GraphDocument graph, Guid nodeId) =>
        graph.FindNode(nodeId)?.Name ?? "?";
}
