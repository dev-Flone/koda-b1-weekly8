using EWallet.Application.Abstractions.Persistence;
using EWallet.Application.Dtos.Transfer;
using EWallet.Application.Exceptions;
using EWallet.Application.Repositories.Interfaces;
using EWallet.Application.Services.Interfaces;
using EWallet.Domain.Entities;
using EWallet.Domain.Enums;
using EWallet.Domain.Exceptions;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EWallet.Application.Services;

public sealed class TransferService(
    IUnitOfWork unitOfWork,
    IWalletRepository walletRepository,
    ITransactionRepository transactionRepository,
    IWalletMutationRepository walletMutationRepository
) : ITransferService
{
    private readonly IUnitOfWork _unitOfWork = unitOfWork;
    private readonly IWalletRepository _walletRepository = walletRepository;
    private readonly ITransactionRepository _transactionRepository = transactionRepository;
    private readonly IWalletMutationRepository _walletMutationRepository = walletMutationRepository;

    public async Task<TransferResponseDto> CreateAsync(CreateTransferRequestDto request, string? idempotencyKey, CancellationToken cancellationToken)
    {
        var normalizedKey = NormalizeIdempotencyKey(idempotencyKey) ?? throw new ArgumentException("Idempotency-Key header is required.", nameof(idempotencyKey));

        var requestHash = CreateRequestHash(request);

        var existing = await _transactionRepository
            .GetByIdempotencyKeyAsync(normalizedKey, cancellationToken);

        if (existing is not null)
        {
            if (!string.Equals(existing.IdempotencyRequestHash, requestHash, StringComparison.Ordinal))
                throw new IdempotencyConflictException("The same Idempotency-Key was used with a different request.");

            return MapToResponse(existing);
        }

        if (request.SenderWalletId == request.ReceiverWalletId)
            throw new InvalidOperationException(
                "You cannot send to your own wallet.");

        if (request.Amount <= 0)
            throw new ArgumentException(
                "Transfer amount must be greater than 0.");

        var firstId = Math.Min(request.SenderWalletId, request.ReceiverWalletId);
        var secondId = Math.Max(request.SenderWalletId, request.ReceiverWalletId);

        var firstWallet = await _walletRepository.GetByIdAsync(firstId, cancellationToken);
        var secondWallet = await _walletRepository.GetByIdAsync(secondId, cancellationToken);

        var sender = (request.SenderWalletId == firstId ? firstWallet : secondWallet)
            ?? throw new KeyNotFoundException("Sender wallet was not found.");

        var receiver = (request.ReceiverWalletId == secondId ? secondWallet : secondWallet)
            ?? throw new KeyNotFoundException("Receiver wallet was not found.");

        if (sender.Status != WalletStatus.ACTIVE || receiver.Status != WalletStatus.ACTIVE) throw new InvalidOperationException("Sender and Receiver wallet should be active.");

        if (sender.Balance < request.Amount)
            throw new InvalidOperationException("Insufficient Balance.");

        await using var dbTransaction =
            await _unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            var senderBalanceBefore = sender.Balance;
            var receiverBalanceBefore = receiver.Balance;

            var senderBalanceAfter = senderBalanceBefore - request.Amount;
            var receiverBalanceAfter = receiverBalanceBefore + request.Amount;

            var transaction = new Transactions(
                referenceNo: GenerateReferenceNo(),
                receiverWalletId: receiver.Id,
                amount: request.Amount,
                type: TransactionType.TRANSFER,
                senderWalletId: sender.Id,
                status: TransactionStatus.SUCCESS,
                description: request.Description,
                completedAtUtc: DateTime.UtcNow,
                idempotencyKey: normalizedKey,
                idempotencyRequestHash: requestHash
            );

            await _transactionRepository.AddAsync(transaction, cancellationToken);

            // Simpan transaksi agar TransactionId tersedia.
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            // Ubah saldo melalui domain methods.
            sender.Debit(request.Amount);
            receiver.Credit(request.Amount);

            _walletRepository.Update(sender);
            _walletRepository.Update(receiver);

            // Catat perubahan saldo.
            var senderMutation = new WalletMutations(
                transaction.Id,
                sender.Id,
                request.Amount,
                senderBalanceBefore,
                senderBalanceAfter,
                WalletMutationDirection.OUT
            );

            var receiverMutation = new WalletMutations(
                transaction.Id,
                receiver.Id,
                request.Amount,
                receiverBalanceBefore,
                receiverBalanceAfter,
                WalletMutationDirection.IN
            );

            await _walletMutationRepository.AddAsync(senderMutation, cancellationToken);
            await _walletMutationRepository.AddAsync(receiverMutation, cancellationToken);

            await _unitOfWork.SaveChangesAsync(cancellationToken);
            await dbTransaction.CommitAsync(cancellationToken);

            return MapToResponse(transaction);
        }
        catch (DuplicateIdempotencyKeyException)
        {
            await dbTransaction.RollbackAsync(cancellationToken);

            var existingTransaction = await _transactionRepository
                .GetByIdempotencyKeyAsync(normalizedKey, cancellationToken);

            if (existingTransaction is not null &&
                string.Equals(existingTransaction.IdempotencyRequestHash, requestHash, StringComparison.Ordinal))
            {
                return MapToResponse(existingTransaction);
            }

            throw;
        }
        catch
        {
            await dbTransaction.RollbackAsync(cancellationToken);
            throw;
        }
    }

    public async Task<List<TransferResponseDto>> GetAllAsync(
        CancellationToken cancellationToken)
    {
        var transactions = await _transactionRepository.GetAllAsync(
            cancellationToken);

        return transactions
            .Where(t => t.Type == TransactionType.TRANSFER)
            .OrderByDescending(t => t.CreatedAtUtc)
            .Select(MapToResponse)
            .ToList();
    }

    public async Task<TransferResponseDto?> GetByIdAsync(
        long id,
        CancellationToken cancellationToken)
    {
        var transaction = await _transactionRepository.GetByIdAsync(
            id,
            cancellationToken);

        if (transaction is null ||
            transaction.Type != TransactionType.TRANSFER)
        {
            return null;
        }

        return MapToResponse(transaction);
    }

    public async Task<List<TransferResponseDto>> GetByWalletIdAsync(
        long walletId,
        CancellationToken cancellationToken)
    {
        var transactions = await _transactionRepository.GetByWalletId(
            walletId,
            cancellationToken);

        return transactions
            .Where(t => t.Type == TransactionType.TRANSFER)
            .OrderByDescending(t => t.CreatedAtUtc)
            .Select(MapToResponse)
            .ToList();
    }

    private static TransferResponseDto MapToResponse(
        Transactions transaction)
    {
        return new TransferResponseDto
        {
            TransactionId = transaction.Id,
            ReferenceNo = transaction.ReferenceNo,
            SenderWalletId = transaction.SenderWalletId!.Value,
            ReceiverWalletId = transaction.ReceiverWalletId,
            Amount = transaction.Amount,
            Status = transaction.Status.ToString(),
            Description = transaction.Description,
            CreatedAtUtc = transaction.CreatedAtUtc,
            CompletedAtUtc = transaction.CompletedAtUtc
        };
    }

    private static string GenerateReferenceNo()
    {
        return $"TRF-{DateTime.UtcNow:yyyyMMddHHmmssfff}-{Guid.NewGuid():N}"[..35]
            .ToUpperInvariant();
    }

    private static string? NormalizeIdempotencyKey(string? idempotencyKey)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
            return null;

        var key = idempotencyKey.Trim();

        if (key.Length is < 16 or > 64)
            throw new ArgumentException(
                "Idempotency-Key must contain between 16 and 64 characters.");

        return key;
    }

    private static string CreateRequestHash(CreateTransferRequestDto request)
    {
        var payload = JsonSerializer.Serialize(new
        {
            request.SenderWalletId,
            request.ReceiverWalletId,
            request.Amount,
            request.Description
        });

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexString(hash);
    }
}
