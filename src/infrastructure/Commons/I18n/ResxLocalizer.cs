using System.Globalization;
using System.Resources;

namespace Commons.I18n;

public sealed class ResxLocalizer(IReadOnlyCollection<ResourceManager> resources)
{
  public string this[string key] =>
    resources
      .Select(resource => resource.GetString(key, CultureInfo.CurrentUICulture))
      .FirstOrDefault(text => text is not null) ?? key;

  public string Format(string key, params object[] arguments) =>
    string.Format(CultureInfo.CurrentCulture, this[key], arguments);
}
