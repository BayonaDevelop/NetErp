using System.ComponentModel.DataAnnotations;

namespace Company.Application.Registration;

public sealed record CompanyUserDTO
{
  private const int EmailMaximumLength = 256;
  private const int PasswordMinimumLength = 8;
  private const int PasswordMaximumLength = 128;

  [Required]
  [MaxLength(EmailMaximumLength)]
  public string? Email { get; init; }

  [Required]
  [StringLength(PasswordMaximumLength, MinimumLength = PasswordMinimumLength)]
  public string? Password { get; init; }
}
