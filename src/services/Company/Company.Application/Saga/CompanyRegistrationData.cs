using Company.Application.Contracts;

namespace Company.Application.Registration.Saga;

public sealed record CompanyRegistrationData
{
  public CompanyData? Company { get; init; }

  public AddressDataDTO? Address { get; init; }

  public string? Email { get; init; }

  public string? PasswordHash { get; init; }

  public int? RoleId { get; init; }

  public long? AddressId { get; init; }

  public long? CompanyId { get; init; }

  public Guid? UserId { get; init; }

  public bool IsUserReleased { get; init; }

  public bool IsAddressReleased { get; init; }

  public CompanyRegistrationData KeepOnlyIdentifiers() =>
    new() { AddressId = AddressId, CompanyId = CompanyId, UserId = UserId };
}
