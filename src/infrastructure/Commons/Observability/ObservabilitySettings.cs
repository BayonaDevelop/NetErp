namespace Commons.Observability;

public sealed class ObservabilitySettings
{
  public const string SectionName = "Observability";

  public string OtlpEndpoint { get; init; } = "http://localhost:4317";

  public string ServiceVersion { get; init; } = "1.0.0";
}
