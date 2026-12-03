using System.Text.Json;

namespace AgroVisionHub.Services.Geospatial;

public static class GeoJsonAreaCalculator
{
    private const double EarthRadiusMeters = 6_371_008.8;
    private const double DegreesToRadians = Math.PI / 180d;

    public static decimal? CalculateHectares(string? geoJson)
    {
        if (!GeoJsonPolygonValidator.TryValidate(geoJson, out _))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(geoJson))
        {
            return null;
        }

        using var document = JsonDocument.Parse(geoJson);
        var rings = document.RootElement.GetProperty("coordinates");
        var areaSquareMeters = RingAreaSquareMeters(rings[0]);
        for (var index = 1; index < rings.GetArrayLength(); index++)
        {
            areaSquareMeters -= RingAreaSquareMeters(rings[index]);
        }

        if (!double.IsFinite(areaSquareMeters) || areaSquareMeters <= 0)
        {
            return null;
        }

        return (decimal)(areaSquareMeters / 10_000d);
    }

    private static double RingAreaSquareMeters(JsonElement ring)
    {
        var positions = ring.EnumerateArray().ToArray();
        var sum = 0d;
        for (var index = 0; index < positions.Length - 1; index++)
        {
            var longitude1 = positions[index][0].GetDouble();
            var latitude1 = positions[index][1].GetDouble() * DegreesToRadians;
            var longitude2 = positions[index + 1][0].GetDouble();
            var latitude2 = positions[index + 1][1].GetDouble() * DegreesToRadians;

            var longitudeDifference = longitude2 - longitude1;
            if (longitudeDifference > 180)
            {
                longitudeDifference -= 360;
            }
            else if (longitudeDifference < -180)
            {
                longitudeDifference += 360;
            }

            sum += longitudeDifference * DegreesToRadians
                * (2 + Math.Sin(latitude1) + Math.Sin(latitude2));
        }

        return Math.Abs(sum * EarthRadiusMeters * EarthRadiusMeters / 2);
    }
}
