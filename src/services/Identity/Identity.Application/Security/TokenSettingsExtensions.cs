using Identity.Application.Resources;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Identity.Application.Security;

public static class TokenSettingsExtensions
{
  public static IServiceCollection AddTokenSettings(this IServiceCollection services, IConfiguration configuration)
  {
    services.AddOptions<TokenSettings>()
      .Bind(configuration)
      .Validate(settings => settings.HasValidTimeOut, Message(IdentityMessages.TokenTimeOutInvalid))
      .Validate(settings => settings.HasValidSigningKey, Message(IdentityMessages.TokenSigningKeyInvalid))
      .ValidateOnStart();
    return services;
  }

  private static string Message(string key) => IdentityMessages.Resources.GetString(key)!;
}
