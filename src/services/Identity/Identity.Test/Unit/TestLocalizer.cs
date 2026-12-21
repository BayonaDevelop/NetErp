using Commons.I18n;
using Identity.Application.Resources;

namespace Identity.Test.Unit;

internal static class TestLocalizer
{
  public static ResxLocalizer Create() => new([IdentityMessages.Resources, CommonMessages.Resources]);
}
