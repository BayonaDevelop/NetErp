using Identity.Application.Dto.Responses;
using Identity.Domain.Entities;

namespace Identity.Application.Security;

public interface ISessionTokenFactory
{
  SessionTokensDTO Create(User user);
}
