namespace Commons.AppServices;

public sealed record HealthReportDTO(string Status, IReadOnlyList<HealthCheckDTO> Checks);
