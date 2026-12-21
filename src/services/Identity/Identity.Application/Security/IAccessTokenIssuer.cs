using Identity.Domain.Entities;

namespace Identity.Application.Security;

public interface IAccessTokenIssuer
{
  IssuedAccessToken Issue(User user, string? roleName);
}
