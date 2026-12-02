using System.Diagnostics;
using EWallet.Domain.Entities;
using EWallet.Domain.Enums;

namespace EWallet.UnitTests.Entities;

public class TransactionsTests
{
    private static Transactions CreateTopUp(TransactionStatus status = TransactionStatus.PENDING)
    {
        return new Transactions(
            referenceNo: "TRX-TEST-001",
            receiverWalletId: 1,
            amount: 100000,
            type: TransactionType.TOPUP,
            status: status,
            idempotencyKey: "idem-test-001",
            idempotencyRequestHash: "hash-test-001"
        );
    }

    [Fact]
    public void Constructor_ShouldInitializedPropertiesCorrectly()
    {
        var before = DateTime.UtcNow;

        var transaction = CreateTopUp();

        var after = DateTime.UtcNow;

        Assert.Equal("TRX-TEST-001", transaction.ReferenceNo);
        Assert.Equal(1, transaction.ReceiverWalletId);
        Assert.Equal(100000, transaction.Amount);
        Assert.Equal(TransactionType.TOPUP, transaction.Type);
        Assert.Equal(TransactionStatus.PENDING, transaction.Status);

        Assert.Equal("idem-test-001", transaction.IdempotencyKey);
        Assert.Equal("hash-test-001", transaction.IdempotencyRequestHash);

        Assert.InRange(transaction.CreatedAtUtc, before, after);
        Assert.Null(transaction.CompletedAtUtc);
    }

    [Fact]
    public void Confirmation_WhenPendingTopUp_ShouldMarkAsSuccess()
    {
        var transaction = CreateTopUp();

        var before = DateTime.UtcNow;

        transaction.Confirmation();

        var after = DateTime.UtcNow;

        Assert.Equal(TransactionStatus.SUCCESS, transaction.Status);

        Assert.NotNull(transaction.CompletedAtUtc);

        Assert.InRange(
            transaction.CompletedAtUtc!.Value,
            before,
            after
        );
    }

    [Fact]
    public void Confirmation_WhenTransactionIsTransfer_ShouldThrowException()
    {
        var transaction = new Transactions(
            referenceNo: "TRX-TEST-002",
            receiverWalletId: 2,
            amount: 50000,
            type: TransactionType.TRANSFER,
            senderWalletId: 1
        );

        Assert.Throws<InvalidOperationException>(() => transaction.Confirmation());

        Assert.Equal(TransactionStatus.PENDING, transaction.Status);
        Assert.Null(transaction.CompletedAtUtc);
    }

    [Theory]
    [InlineData(TransactionStatus.SUCCESS)]
    [InlineData(TransactionStatus.FAILED)]
    public void Confirmation_WhenTransactionIsNotPending_ShouldThrowException(TransactionStatus status)
    {
        var transaction = CreateTopUp(status);

        Assert.Throws<InvalidOperationException>(() => transaction.Confirmation());
    }

    [Fact]
    public void Expire_WhenPendingTopUp_ShouldMarkAsFailed()
    {
        var transaction = CreateTopUp();

        transaction.Expire();

        Assert.Equal(TransactionStatus.FAILED, transaction.Status);
        Assert.Null(transaction.CompletedAtUtc);
    }

    [Fact]
    public void Expire_WhenTransactionIsTransfer_ShoulThrowException()
    {
        var transaction = new Transactions(
            referenceNo: "TRX-TEST-003",
            receiverWalletId: 2,
            amount: 50000,
            type: TransactionType.TRANSFER,
            senderWalletId: 1
        );

        Assert.Throws<InvalidOperationException>(() => transaction.Expire());

        Assert.Equal(TransactionStatus.PENDING, transaction.Status);
    }

    [Theory]
    [InlineData(TransactionStatus.SUCCESS)]
    [InlineData(TransactionStatus.FAILED)]
    public void Expire_WhenTransactionIsNotPending_ShouldThrowException(
    TransactionStatus status)
    {
        var transaction = CreateTopUp(status);

        Assert.Throws<InvalidOperationException>(
            () => transaction.Expire()
        );
    }
}
