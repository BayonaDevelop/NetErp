namespace Company.Application.Registration.Saga;

public enum SagaSaveResult
{
  Saved,
  Conflict,
  DuplicateCompany
}
