namespace Identity.Application.Registration;

internal static class UserRegistration
{
  public const string Operation = "identity.register-user";

  /// <summary>
  /// Alta y liberación de una misma saga se atienden de una en una.
  /// </summary>
  public static string LockName(Guid sagaId) => $"{Operation}:{sagaId}";
}
