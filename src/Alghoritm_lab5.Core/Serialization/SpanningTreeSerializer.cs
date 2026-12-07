using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Alghoritm_lab5.Core.Models;

namespace Alghoritm_lab5.Core.Serialization;

public sealed class SpanningTreeSnapshot
{
    public required GraphDocument Graph { get; init; }

    public required IReadOnlyList<Guid> TreeEdgeIds { get; init; }

    public double TotalWeight { get; init; }
}

/// <summary>Сохранение и загрузка графа вместе с построенным остовным деревом.</summary>
public static class SpanningTreeSerializer
{
    public const string FormatName = "graph-lab-mst";

    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
    };

    public static string Serialize(
        GraphDocument graph,
        IReadOnlyCollection<Guid> treeEdgeIds,
        double totalWeight)
    {
        var dto = new SpanningTreeDto
        {
            Format = FormatName,
            Version = 1,
            Graph = GraphSerializer.ToDto(graph),
            TreeEdgeIds = treeEdgeIds.ToList(),
            TotalWeight = totalWeight,
        };

        return JsonSerializer.Serialize(dto, Options);
    }

    public static SpanningTreeSnapshot Deserialize(string json)
    {
        var dto = JsonSerializer.Deserialize<SpanningTreeDto>(json, Options)
                  ?? throw new FormatException("Файл остовного дерева пуст или имеет неверный формат.");

        return FromDto(dto);
    }

    private static SpanningTreeSnapshot FromDto(SpanningTreeDto dto)
    {
        if (!string.IsNullOrWhiteSpace(dto.Format) &&
            !string.Equals(dto.Format, FormatName, StringComparison.OrdinalIgnoreCase))
        {
            throw new FormatException($"Неизвестный формат файла: «{dto.Format}». Ожидался «{FormatName}».");
        }

        var graph = GraphSerializer.FromDto(dto.Graph);
        var existing = graph.Edges.Select(edge => edge.Id).ToHashSet();
        var treeIds = (dto.TreeEdgeIds ?? []).Where(existing.Contains).ToList();

        return new SpanningTreeSnapshot
        {
            Graph = graph,
            TreeEdgeIds = treeIds,
            TotalWeight = dto.TotalWeight,
        };
    }

    public static async Task SaveAsync(
        Stream stream,
        GraphDocument graph,
        IReadOnlyCollection<Guid> treeEdgeIds,
        double totalWeight,
        CancellationToken cancellationToken = default)
    {
        var dto = new SpanningTreeDto
        {
            Format = FormatName,
            Version = 1,
            Graph = GraphSerializer.ToDto(graph),
            TreeEdgeIds = treeEdgeIds.ToList(),
            TotalWeight = totalWeight,
        };

        await JsonSerializer.SerializeAsync(stream, dto, Options, cancellationToken);
    }

    public static async Task<SpanningTreeSnapshot> LoadAsync(
        Stream stream,
        CancellationToken cancellationToken = default)
    {
        var dto = await JsonSerializer.DeserializeAsync<SpanningTreeDto>(stream, Options, cancellationToken)
                  ?? throw new FormatException("Файл остовного дерева пуст или имеет неверный формат.");

        return FromDto(dto);
    }

    private sealed class SpanningTreeDto
    {
        public string Format { get; set; } = FormatName;

        public int Version { get; set; } = 1;

        public GraphDto Graph { get; set; } = new();

        public List<Guid>? TreeEdgeIds { get; set; } = [];

        public double TotalWeight { get; set; }
    }
}
