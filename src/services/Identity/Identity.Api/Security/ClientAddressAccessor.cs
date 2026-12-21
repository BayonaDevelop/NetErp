using Identity.Application.Security;

namespace Identity.Api.Security;

public sealed class ClientAddressAccessor(IHttpContextAccessor accessor) : IClientAddressAccessor
{
  private const int MaximumLength = 64;

  public string? IpAddress
  {
    get
    {
      var address = accessor.HttpContext?.Connection.RemoteIpAddress?.ToString();
      return address is { Length: > MaximumLength } ? address[..MaximumLength] : address;
    }
  }
}
