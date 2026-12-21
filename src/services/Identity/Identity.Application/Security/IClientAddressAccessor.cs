namespace Identity.Application.Security;

public interface IClientAddressAccessor
{
  string? IpAddress { get; }
}
