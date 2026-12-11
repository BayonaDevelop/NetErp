using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Commons.ExceptionHandlers;

internal static class ProblemResponseExtensions
{
  public static async Task WriteProblemAsync<TProblem>(
    this HttpContext context, TProblem problem, CancellationToken cancellationToken) where TProblem : ProblemDetails
  {
    context.Response.StatusCode = problem.Status!.Value;
    await context.Response
      .WriteAsJsonAsync(problem, options: null, "application/problem+json", cancellationToken)
      .ConfigureAwait(false);
  }
}
