using Microsoft.AspNetCore.Mvc.Testing;

namespace EWallet.IntegrationTests.Fixtures;

public class EWalletApiFactory(string connectionString) : WebApplicationFactory<Program>
{

}
