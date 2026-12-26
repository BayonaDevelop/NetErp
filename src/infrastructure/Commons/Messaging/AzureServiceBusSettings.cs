namespace Commons.Messaging;

public sealed class AzureServiceBusSettings
{
  public const string SectionName = "AzureServiceBus";

  public string ConnectionString { get; init; } = string.Empty;

  /// <summary>
  /// Solo la necesita el emulador, que administra las colas en otro puerto. Vacía en Azure.
  /// </summary>
  public string AdministrationConnectionString { get; init; } = string.Empty;

  public bool IsEmulator => !string.IsNullOrWhiteSpace(AdministrationConnectionString);
}
