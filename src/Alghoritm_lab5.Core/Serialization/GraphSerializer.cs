using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Alghoritm_lab5.Core.Models;

namespace Alghoritm_lab5.Core.Serialization;

/// <summary>Сохранение и загрузка графа в JSON.</summary>
public static class GraphSerializer
{
    public const string FormatName = "graph-lab";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string Serialize(GraphDocument graph) =>
        JsonSerializer.Serialize(ToDto(graph), Options);

    public static GraphDocument Deserialize(string json)
    {
        var dto = JsonSerializer.Deserialize<GraphDto>(json, Options)
                  ?? throw new FormatException("Файл графа пуст или имеет неверный формат.");

        return FromDto(dto);
    }

    public static async Task SaveAsync(Stream stream, GraphDocument graph, CancellationToken cancellationToken = default) =>
        await JsonSerializer.SerializeAsync(stream, ToDto(graph), Options, cancellationToken);

    public static async Task<GraphDocument> LoadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        var dto = await JsonSerializer.DeserializeAsync<GraphDto>(stream, Options, cancellationToken)
                  ?? throw new FormatException("Файл графа пуст или имеет неверный формат.");

        return FromDto(dto);
    }

    internal static GraphDto ToDto(GraphDocument graph) => new()
    {
        Format = FormatName,
        Version = 1,
        Name = graph.Name,
        IsDirected = graph.IsDirected,
        Nodes = graph.Nodes.Select(node => new NodeDto
        {
            Id = node.Id,
            Name = node.Name,
            X = node.X,
            Y = node.Y,
        }).ToList(),
        Edges = graph.Edges.Select(edge => new EdgeDto
        {
            Id = edge.Id,
            From = edge.FromId,
            To = edge.ToId,
            Weight = edge.Weight,
        }).ToList(),
    };

    internal static GraphDocument FromDto(GraphDto dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.Format) &&
            !string.Equals(dto.Format, FormatName, StringComparison.OrdinalIgnoreCase))
        {
            throw new FormatException($"Неизвестный формат файла: «{dto.Format}». Ожидался «{FormatName}».");
        }

        var graph = new GraphDocument
        {
            Name = string.IsNullOrWhiteSpace(dto.Name) ? "Импортированный граф" : dto.Name,
            IsDirected = dto.IsDirected,
        };

        var idMap = new Dictionary<Guid, Guid>();
        foreach (var nodeDto in dto.Nodes ?? [])
        {
            var id = nodeDto.Id == Guid.Empty || idMap.ContainsValue(nodeDto.Id)
                ? Guid.NewGuid()
                : nodeDto.Id;
            idMap[nodeDto.Id == Guid.Empty ? id : nodeDto.Id] = id;
            graph.Nodes.Add(new GraphNode
            {
                Id = id,
                Name = string.IsNullOrWhiteSpace(nodeDto.Name) ? $"V{graph.Nodes.Count + 1}" : nodeDto.Name,
                X = nodeDto.X,
                Y = nodeDto.Y,
            });
        }

        var usedEdgeIds = new HashSet<Guid>();
        foreach (var edgeDto in dto.Edges ?? [])
        {
            if (!idMap.TryGetValue(edgeDto.From, out var from) ||
                !idMap.TryGetValue(edgeDto.To, out var to))
            {
                continue;
            }

            var edge = graph.AddEdge(from, to, Math.Max(0.01, edgeDto.Weight));
            if (edge is null)
            {
                continue;
            }

            if (edgeDto.Id != Guid.Empty && usedEdgeIds.Add(edgeDto.Id))
            {
                // Идентификатор сохраняем для файлов остовного дерева; заменить init-свойство
                // у уже созданного ребра нельзя, поэтому пересоздаём ребро с нужным Id.
                var index = graph.Edges.IndexOf(edge);
                if (index >= 0)
                {
                    graph.Edges[index] = new GraphEdge
                    {
                        Id = edgeDto.Id,
                        FromId = edge.FromId,
                        ToId = edge.ToId,
                        Weight = edge.Weight,
                    };
                }
            }
        }

        return graph;
    }
}

internal sealed class GraphDto
{
    public string Format { get; set; } = GraphSerializer.FormatName;

    public int Version { get; set; } = 1;

    public string Name { get; set; } = string.Empty;

    public bool IsDirected { get; set; }

    public List<NodeDto>? Nodes { get; set; } = [];

    public List<EdgeDto>? Edges { get; set; } = [];
}

internal sealed class NodeDto
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public double X { get; set; }

    public double Y { get; set; }
}

internal sealed class EdgeDto
{
    public Guid Id { get; set; }

    public Guid From { get; set; }

    public Guid To { get; set; }

    public double Weight { get; set; }
}
