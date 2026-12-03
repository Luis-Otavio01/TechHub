namespace AgroVisionHub.Services.EquipmentIntegration;

public sealed record EquipmentIntegrationDescriptor(
    string Manufacturer,
    string? Model,
    string? SerialNumber);

/// <summary>Contrato para adaptadores específicos de integração, sem conexão simulada.</summary>
public interface IEquipmentIntegrationProvider
{
    string ProviderName { get; }

    bool Supports(EquipmentIntegrationDescriptor equipment);
}

/// <summary>Contrato para leitura futura de telemetria de tratores.</summary>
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
