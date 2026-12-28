using Commons.Mediator;
using Identity.Application.Dto.Responses;
using Identity.Application.Validators;
using Identity.Domain.Repositories;

namespace Identity.Application.Queries;

public sealed class GetCompanyUsersQueryHandler(IUserRepository repository)
  : IQueryHandler<GetCompanyUsersQuery, CompanyUsersPageDTO>
{
  public async Task<CompanyUsersPageDTO> HandleAsync(GetCompanyUsersQuery query, CancellationToken cancellationToken)
  {
    var page = await repository
      .ListByCompanyAsync(
        GetCompanyUsersQueryValidator.ParseCompanyId(query.CompanyId), query.Pagination.Page,
        query.Pagination.PageSize, cancellationToken)
      .ConfigureAwait(false);
    List<CompanyUserDTO> items =
    [
      .. page.Items.Select(user =>
      {
        var role = user.UserRoles.OrderBy(userRole => userRole.RoleId).Select(userRole => userRole.Role).FirstOrDefault();
        return new CompanyUserDTO(
          user.Id, user.Email, user.IsActive, role is null ? null : new RoleDTO(role.Id, role.Name));
      })
    ];
    return new CompanyUsersPageDTO(items, page.TotalCount);
  }
}
