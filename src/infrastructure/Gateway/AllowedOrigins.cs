namespace Gateway;

/// <summary>
/// Orígenes que pueden llamar al Gateway desde un navegador, leídos del secret ALLOWED_ORIGINS.
/// </summary>
internal static class AllowedOrigins
{
  private const string SecretName = "ALLOWED_ORIGINS";

  public static string[] Read(IConfiguration configuration) =>
  [
    .. (configuration[SecretName] ?? string.Empty)
      .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
      .Select(ToOrigin)
  ];

  /// <summary>
  /// El navegador envía el origen sin la diagonal final: se conservan solo el esquema, el servidor y el puerto.
  /// </summary>
  private static string ToOrigin(string url)
  {
    if (!Uri.TryCreate(url, UriKind.Absolute, out var uri)
      || (string.Compare(uri.Scheme, Uri.UriSchemeHttp, StringComparison.Ordinal) != 0
        && string.Compare(uri.Scheme, Uri.UriSchemeHttps, StringComparison.Ordinal) != 0))
    {
      throw new InvalidOperationException($"{SecretName} must be a list of http or https URLs separated by ';'.");
    }

    return uri.GetLeftPart(UriPartial.Authority);
  }
}
