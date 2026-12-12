using System.Globalization;
using System.Resources;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Localization;
using Microsoft.Extensions.DependencyInjection;

namespace Commons.I18n;

public static class MultiLanguageExtensions
{
  public const string DefaultLanguage = "es-MX";

  public static readonly string[] SupportedLanguages = [DefaultLanguage, "en-US"];

  public static IServiceCollection AddMultiLanguageSupport(
    this IServiceCollection services, params ResourceManager[] specResources)
  {
    services.AddSingleton(new ResxLocalizer([.. specResources, CommonMessages.Resources]));
    services.Configure<RequestLocalizationOptions>(options =>
    {
      List<CultureInfo> cultures = [.. SupportedLanguages.Select(CultureInfo.GetCultureInfo)];
      options.DefaultRequestCulture = new RequestCulture(DefaultLanguage);
      options.SupportedCultures = cultures;
      options.SupportedUICultures = cultures;
      options.RequestCultureProviders = [new AcceptLanguageHeaderRequestCultureProvider()];
    });
    return services;
  }
}
