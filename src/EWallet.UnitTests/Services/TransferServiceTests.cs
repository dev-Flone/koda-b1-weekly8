using EWallet.Application.Abstractions.Caching;
using EWallet.Application.Abstractions.Persistence;
using EWallet.Application.Dtos.Transfer;
using EWallet.Application.Repositories.Interfaces;
using EWallet.Application.Services;
using Moq;

namespace EWallet.UnitTests.Services;

public class TransferServiceTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IWalletRepository> _walletRepositoryMock = new();
    private readonly Mock<ITransactionRepository> _transactionRepositoryMock = new();
    private readonly Mock<IWalletMutationRepository> _walletMutationRepositoryMock = new();
    private readonly Mock<ICacheService> _cacheService = new();

    private readonly TransferService _sut;

    private const string ValidIdempotencyKey = "transfer-test-key-001";

    public TransferServiceTests()
    {
        _sut = new TransferService(
            _unitOfWorkMock.Object,
            _walletRepositoryMock.Object,
            _transactionRepositoryMock.Object,
            _walletMutationRepositoryMock.Object,
            _cacheService.Object
        );

        _transactionRepositoryMock
            .Setup(x => x.GetByIdempotencyKeyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((EWallet.Domain.Entities.Transactions?)null);
    }

    private static CreateTransferRequestDto CreateRequest(
        long senderWalletId = 1,
        long receiverWalletId = 2,
        decimal amount = 100000,
        string? description = "Test Transfer"
    )
    {
        return new CreateTransferRequestDto
        {
            SenderWalletId = senderWalletId,
            ReceiverWalletId = receiverWalletId,
            Amount = amount,
            Description = description
        };
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    public async Task CreateAsync_WhenIdempotencyKeyIsMissing_ShouldThrowException(string? idempotencyKey)
    {
        var request = CreateRequest();

        var exception = await Assert.ThrowsAsync<ArgumentException>(() => _sut.CreateAsync(request, idempotencyKey, CancellationToken.None));

        Assert.Contains("Idempotency-Key", exception.Message);

        _transactionRepositoryMock.Verify(
            x => x.GetByIdempotencyKeyAsync(
                It.IsAny<string>(),
                It.IsAny<CancellationToken>()
            ), Times.Never
        );
    }

    [Theory]
    [InlineData("short")]
    [InlineData("123456789012345")]
    public async Task CreateAsync_WhenIdempotencyKeyIsTooShort_ShouldThrowException(string idempotencyKey)
    {
        var request = CreateRequest();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _sut.CreateAsync(request, idempotencyKey, CancellationToken.None));

        _transactionRepositoryMock.Verify(x => x.GetByIdempotencyKeyAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenIdempotencyKeyIsTooLong_ShouldThrowException()
    {
        var request = CreateRequest();
        var idempotencyKey = new string('a', 65);

        await Assert.ThrowsAsync<ArgumentException>(() => _sut.CreateAsync(request, idempotencyKey, CancellationToken.None));
    }

    [Fact]
    public async Task CreateAsync_WhenSenderAndReceiverAreSame_ShouldThrowException()
    {
        var request = CreateRequest(senderWalletId: 1, receiverWalletId: 1);

        await Assert.ThrowsAsync<InvalidOperationException>(() => _sut.CreateAsync(request, ValidIdempotencyKey, CancellationToken.None));

        _walletRepositoryMock.Verify(x => x.GetByIdAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100000)]
    public async Task CreateAsync_WhenAmountIsNullPositive_ShouldThrowException(decimal amount)
    {
        var request = CreateRequest(amount: amount);

        await Assert.ThrowsAsync<ArgumentException>(() => _sut.CreateAsync(request, ValidIdempotencyKey, CancellationToken.None));

        _walletRepositoryMock.Verify(x => x.GetByIdAsync(It.IsAny<long>(), It.IsAny<CancellationToken>()), Times.Never);
    }
}
