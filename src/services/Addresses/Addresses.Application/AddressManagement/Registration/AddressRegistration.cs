namespace Addresses.Application.AddressManagement.Registration;

internal static class AddressRegistration
{
  public const string Operation = "addresses.register-address";

  /// <summary>
  /// Las sagas registran y liberan direcciones de una en una: así ninguna usa una dirección que otra está borrando.
  /// </summary>
  public const string LockName = Operation;
}
