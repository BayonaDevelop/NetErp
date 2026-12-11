namespace Addresses.Application.Text;

internal static class TextExtensions
{
  public static string? TrimToNull(this string? text) =>
    string.IsNullOrWhiteSpace(text) ? null : text.Trim();
}
