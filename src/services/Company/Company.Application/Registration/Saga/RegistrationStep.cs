namespace Company.Application.Registration.Saga;

public static class RegistrationStep
{
  public const string ValidatingUser = nameof(ValidatingUser);
  public const string RegisteringAddress = nameof(RegisteringAddress);
  public const string RegisteringUser = nameof(RegisteringUser);
  public const string Releasing = nameof(Releasing);
  public const string Completed = nameof(Completed);
  public const string Failed = nameof(Failed);
}
