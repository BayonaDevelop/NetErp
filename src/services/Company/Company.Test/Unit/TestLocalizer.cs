using Commons.I18n;
using Company.Application.Resources;

namespace Company.Test.Unit;

internal static class TestLocalizer
{
  public static ResxLocalizer Create() => new([CompanyMessages.Resources, CommonMessages.Resources]);
}
