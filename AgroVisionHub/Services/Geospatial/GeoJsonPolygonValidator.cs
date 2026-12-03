using System.Text.Json;

namespace AgroVisionHub.Services.Geospatial;

public static class GeoJsonPolygonValidator
{
    public const int MaximumJsonLength = 262144;
    private const int MaximumPositions = 5000;

    public static bool TryValidate(string? geoJson, out string error)
    {
        error = string.Empty;
        if (string.IsNullOrWhiteSpace(geoJson))
        {
            return true;
        }

        if (geoJson.Length > MaximumJsonLength)
        {
            error = "O GeoJSON excede o tamanho máximo permitido.";
            return false;
        }

        try
        {
            using var document = JsonDocument.Parse(geoJson, new JsonDocumentOptions
            {
                MaxDepth = 16,
                AllowTrailingCommas = false,
                CommentHandling = JsonCommentHandling.Disallow
            });

            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("type", out var type)
                || type.ValueKind != JsonValueKind.String
                || type.GetString() != "Polygon"
                || !root.TryGetProperty("coordinates", out var rings)
                || rings.ValueKind != JsonValueKind.Array
                || rings.GetArrayLength() == 0)
            {
                error = "Informe um GeoJSON do tipo Polygon com ao menos um anel.";
                return false;
            }

            var positionCount = 0;
            foreach (var ring in rings.EnumerateArray())
            {
                if (!TryValidateRing(ring, ref positionCount, out error))
                {
                    return false;
                }
            }

            return true;
        }
        catch (JsonException)
        {
            error = "O limite do talhão deve ser um GeoJSON válido.";
            return false;
        }
    }

    private static bool TryValidateRing(
        JsonElement ring,
        ref int positionCount,
        out string error)
    {
        error = string.Empty;
        if (ring.ValueKind != JsonValueKind.Array || ring.GetArrayLength() < 4)
        {
            error = "Cada anel do polígono deve conter pelo menos quatro posições.";
            return false;
        }

        var positions = new List<(decimal Longitude, decimal Latitude)>(ring.GetArrayLength());
        var uniquePositions = new HashSet<(decimal Longitude, decimal Latitude)>();

        foreach (var position in ring.EnumerateArray())
        {
            if (++positionCount > MaximumPositions)
            {
                error = $"O polígono pode conter no máximo {MaximumPositions} posições.";
                return false;
            }

            if (position.ValueKind != JsonValueKind.Array
                || position.GetArrayLength() != 2)
            {
                error = "Cada posição GeoJSON deve conter longitude e latitude.";
                return false;
            }

            var values = position.EnumerateArray().ToArray();
            // A ordem GeoJSON é longitude primeiro e latitude depois.
            if (!values[0].TryGetDecimal(out var longitude)
                || !values[1].TryGetDecimal(out var latitude)
                || longitude is < -180 or > 180
                || latitude is < -90 or > 90)
            {
                error = "As posições devem usar [longitude, latitude] dentro dos limites geográficos.";
                return false;
            }

            positions.Add((longitude, latitude));
            uniquePositions.Add((longitude, latitude));
        }

        if (positions[0] != positions[^1])
        {
            error = "O primeiro e o último ponto de cada anel devem ser iguais para fechar o polígono.";
            return false;
        }

        uniquePositions.Remove(positions[^1]);
        if (uniquePositions.Count < 3)
        {
            error = "Cada anel deve conter ao menos três vértices distintos.";
            return false;
        }

        return true;
    }
}
