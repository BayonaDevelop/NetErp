using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Addresses.Test.Integration;

public sealed class AddressesApiFactory(string? connectionString) : WebApplicationFactory<Program>
{
  public const string UnreachableConnectionString =
    "Data Source=127.0.0.1,1;Initial Catalog=none;User ID=none;Password=none;Connect Timeout=1;Encrypt=False";

  public AddressesApiFactory() : this(SqlServerFixture.ConnectionString)
  {
  }

  protected override void ConfigureWebHost(IWebHostBuilder builder)
  {
    builder.UseEnvironment("Testing");
    if (connectionString is not null)
    {
      builder.UseSetting("ConnectionStrings:Addresses", connectionString);
    }
  }
}
