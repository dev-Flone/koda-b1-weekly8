
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace EWallet.UnitTests.Resilience;

public class SqlServerRetryTests
{
    [Fact]
    public async Task ExecutionStrategy_ShouldRetry_WhenTransientTimeoutOccurs()
    {
        var options = new DbContextOptionsBuilder<DbContext>()
            .UseSqlServer(
                "Server=localhost;Database=EWalletDb;Integrated Security=True;TrustServerCertificate=True;",
                sqlOptions => sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromMilliseconds(10),
                    errorNumbersToAdd: null
                ))
            .Options;

        await using var context = new DbContext(options);

        var strategy = context.Database.CreateExecutionStrategy();

        var attempts = 0;

        var result = await strategy.ExecuteAsync(() =>
        {
            attempts++;

            if (attempts == 1)
                throw new TimeoutException("Simulated transient timeout.");

            return Task.FromResult("success");
        });

        Assert.Equal(2, attempts);
        Assert.Equal("success", result);
    }

    [Fact]
    public async Task ExecutionStrategy_ShouldStopAfterMaximumRetries()
    {
        var options = new DbContextOptionsBuilder<DbContext>()
            .UseSqlServer(
                "Server=localhost;Database=EWalletDb;Integrated Security=True;TrustServerCertificate=True;",
                sqlOptions => sqlOptions.EnableRetryOnFailure(
                    maxRetryCount: 3,
                    maxRetryDelay: TimeSpan.FromMilliseconds(10),
                    errorNumbersToAdd: null
                ))
            .Options;

        await using var context = new DbContext(options);

        var strategy = context.Database.CreateExecutionStrategy();

        var attempts = 0;

        await Assert.ThrowsAsync<RetryLimitExceededException>(
            () => strategy.ExecuteAsync<string>(() =>
            {
                attempts++;

                throw new TimeoutException("Simulated persistent timeout.");
            })
        );

        Assert.Equal(4, attempts);
    }
}
