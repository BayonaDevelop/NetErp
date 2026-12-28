using Addresses.Application.Common;
using Addresses.Application.Dto.Responses;
using Addresses.Domain.Repositories;
using Commons.Mediator;

namespace Addresses.Application.Queries;

public sealed class GetStatesQueryHandler(ICatalogRepository repository)
  : IQueryHandler<GetStatesQuery, PagedResult<StateDTO>>
{
  public async Task<PagedResult<StateDTO>> HandleAsync(
    GetStatesQuery query, CancellationToken cancellationToken)
  {
    var page = await repository
      .SearchCitiesAsync(ParentIdentifier.Parse<int>(query.CountryId), query.ToSearch(), cancellationToken)
      .ConfigureAwait(false);
    return page.Map(state => new StateDTO(state.Id, state.Name, state.CoatOfArms));
  }
}
