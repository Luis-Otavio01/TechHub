namespace AgroVisionHub.Services.EquipmentIntegration;

public sealed record EquipmentIntegrationDescriptor(
    string Manufacturer,
    string? Model,
    string? SerialNumber);

public interface IEquipmentIntegrationProvider
{
    string ProviderName { get; }

    bool Supports(EquipmentIntegrationDescriptor equipment);
}

public interface ITractorTelemetryProvider : IEquipmentIntegrationProvider
{
    Task<TractorTelemetrySnapshot?> ReadLatestAsync(
        EquipmentIntegrationDescriptor equipment,
        CancellationToken cancellationToken);
}

public sealed record TractorTelemetrySnapshot(
    DateTimeOffset ObservedAt,
    decimal? Latitude,
    decimal? Longitude,
    decimal? HourMeter,
    decimal? FuelConsumption,
    decimal? Speed);
