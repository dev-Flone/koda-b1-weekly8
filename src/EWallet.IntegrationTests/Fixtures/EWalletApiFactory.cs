using EWallet.Application.Repositories.Interfaces;
using EWallet.Domain.Entities;
using EWallet.Domain.Enums;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Moq;

namespace EWallet.IntegrationTests.Fixtures;

public class EWalletApiFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureTestServices(services =>
        {
            var repositoryMock = new Mock<ITransactionRepository>();

            var transaction = new Transactions(
                referenceNo: "rn-010-001-",
                receiverWalletId: 2,
                amount: 100000,
                type: TransactionType.TOPUP,
                senderWalletId: null,
                status: TransactionStatus.SUCCESS,
                description: null,
                completedAtUtc: null,
                idempotencyKey: "idem-key-001-002-003",
                idempotencyRequestHash: null
            );

            repositoryMock.Setup(repository =>
                repository.GetByIdAsync(1, It.IsAny<CancellationToken>())
            ).ReturnsAsync(transaction);

            repositoryMock.Setup(repository =>
                repository.GetByIdAsync(99, It.IsAny<CancellationToken>())
            ).ReturnsAsync((Transactions?)null);


            services.RemoveAll<ITransactionRepository>();

            services.AddScoped(_ => repositoryMock.Object);
        });
    }
}
