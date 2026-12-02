using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace EWallet.IntegrationTests.Fixtures;

public class EWalletApiFactory(string connectionString) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.UseSetting("ConnectionStrings:EwalletDb", connectionString);

        builder.UseSetting(
            "Jwt:SecretKey",
            Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("integration-test-secret-key-32-bytes"))
        );
    }
}
