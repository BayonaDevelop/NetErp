using Commons.ExceptionHandlers;
using Commons.Mediator;
using Identity.Application.Security;
using Identity.Application.Session;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Api.Authentication;

public static class JwtAuthenticationExtensions
{
  private const string RevokedToken = "The token was issued before the last logout.";

  public static IServiceCollection AddJwtAuthentication(this IServiceCollection services)
  {
    services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
    services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
      .Configure<IOptions<TokenSettings>, TimeProvider>((options, settings, clock) =>
      {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
          ValidIssuer = TokenNames.Issuer,
          ValidAudience = TokenNames.Audience,
          IssuerSigningKey = new SymmetricSecurityKey(settings.Value.SigningKeyBytes),
          ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
          ClockSkew = TimeSpan.Zero,
          NameClaimType = JwtRegisteredClaimNames.Sub,
          RoleClaimType = TokenNames.RoleClaim,
          LifetimeValidator = (notBefore, expires, _, _) => IsWithinLifetime(notBefore, expires, clock)
        };
        options.Events = new JwtBearerEvents
        {
          OnTokenValidated = RejectTokensBeforeLogoutAsync,
          OnChallenge = async context =>
          {
            context.HandleResponse();
            await context.HttpContext.WriteUnauthorizedProblemAsync(context.HttpContext.RequestAborted)
              .ConfigureAwait(false);
          }
        };
      });
    services.AddAuthorization();
    return services;
  }

  private static async Task RejectTokensBeforeLogoutAsync(TokenValidatedContext context)
  {
    if (!SessionClaims.TryGetUserId(context.Principal, out var userId)
      || context.SecurityToken is not JsonWebToken token)
    {
      context.Fail(RevokedToken);
      return;
    }

    var mediator = context.HttpContext.RequestServices.GetRequiredService<IMediator>();
    var state = await mediator
      .QueryAsync(new GetLoggedOutAtQuery(userId), context.HttpContext.RequestAborted)
      .ConfigureAwait(false);
    if (!state.UserExists || (state.LoggedOutAt is { } loggedOutAt && token.IssuedAt.Ticks <= loggedOutAt.Ticks))
    {
      context.Fail(RevokedToken);
    }
  }

  private static bool IsWithinLifetime(DateTime? notBefore, DateTime? expires, TimeProvider clock)
  {
    var now = clock.GetUtcNow().UtcDateTime;
    return expires is not null && now < expires.Value && (notBefore is null || notBefore.Value <= now);
  }
}
