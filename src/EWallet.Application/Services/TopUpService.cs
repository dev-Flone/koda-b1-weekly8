
using EWallet.Application.Abstractions.Caching;
using EWallet.Application.Abstractions.Persistence;
using EWallet.Application.Common;
using EWallet.Application.Dtos.TopUps;
using EWallet.Application.Interfaces;
using EWallet.Application.Repositories.Interfaces;
using EWallet.Application.Services.Interfaces;
using EWallet.Domain.Entities;
using EWallet.Domain.Enums;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace EWallet.Application.Services;

public sealed class TopUpService(
    IIdempotencyKeyRepository idempotencyKeyRepository,
    ITopUpRequestRepository topUpRequestRepository,
    IWalletRepository walletRepository,
    ITransactionRepository transactionRepository,
    IUnitOfWork unitOfWork,
    ILogger<TopUpService> logger,
    ICacheService cacheService
) : ITopUpService
{
    private const string CreateTopUpEndpoint = "POST:/api/top-ups";
    private readonly ILogger<TopUpService> _logger = logger;
    private readonly ICacheService _cacheService = cacheService;

    public async Task<Result<TopUpResponseDto>> ConfirmAsync(long id, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Confirm Top Up Request");

        try
        {
            var topUp = await topUpRequestRepository.GetByIdAsync(id, cancellationToken) ?? throw new KeyNotFoundException($"Top-up request with Id {id} was not found");

            if (topUp.Status == TopUpRequestStatus.PAID) return Result<TopUpResponseDto>.Success(MapToResponse(topUp));

            await using var dbtx = await unitOfWork.BeginTransactionAsync(cancellationToken);

            var wallet = await walletRepository.GetByIdAsync(topUp.WalletId, cancellationToken) ?? throw new KeyNotFoundException($"Wallet with ID {topUp.WalletId} was not found");

            _logger.LogInformation("TopUp ID: {Id}, Status: {Status}, ExpiresAtUtc: {ExpiresAtUtc}, CurrentUtc: {CurrentUtc}", topUp.Id, topUp.Status, topUp.ExpiresAtUtc, DateTime.UtcNow);

            topUp.Confirmation();
            wallet.Credit(topUp.Amount);

            topUpRequestRepository.Update(topUp);
            walletRepository.Update(wallet);

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await dbtx.CommitAsync(cancellationToken);

            // Invalidate wallet cache
            await _cacheService.RemoveAsync($"wallet:user:{wallet.UserId}");

            return Result<TopUpResponseDto>.Success(MapToResponse(topUp));
        }
        catch (ArgumentException e)
        {
            _logger.LogWarning("Confirmation rejected for TopUp Request with ID {Id}: {Message}", id, e.Message);

            return Result<TopUpResponseDto>.Failure(ResultErrorType.Conflict, e.Message);
        }
    }

    public async Task<TopUpResponseDto> CreateAsync(CreateTopUpRequest request, string? idempotencyKey, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Creating Top-Up request for walletId {WalletId}, Amount {Amount}", request.WalletId, request.Amount);

        if (string.IsNullOrWhiteSpace(idempotencyKey))
            throw new ArgumentException("Idempotency key is required.", nameof(idempotencyKey));

        var normalizedKey = idempotencyKey.Trim();

        var requestHash = ComputeHash(string.Join("|",
            request.WalletId.ToString(CultureInfo.InvariantCulture),
            request.PaymentMethodId.ToString(CultureInfo.InvariantCulture),
            request.Amount.ToString(CultureInfo.InvariantCulture)
        ));

        var existingKey = await idempotencyKeyRepository.GetAsync(request.WalletId, normalizedKey, CreateTopUpEndpoint, cancellationToken);

        if (existingKey is not null)
        {
            if (existingKey.RequestHash != requestHash) throw new InvalidOperationException("Idempotency-key has already been used for a different request payload");

            if (existingKey.Status == IdempotencyStatus.PROCESSING) throw new InvalidOperationException("A request with this Idempotency-key is currently being processed.");

            if (existingKey.Status == IdempotencyStatus.COMPLETED && !string.IsNullOrWhiteSpace(existingKey.ResponseBody))
            {
                return JsonSerializer.Deserialize<TopUpResponseDto>(existingKey.ResponseBody) ?? throw new InvalidOperationException("Failed to deserialize cached top-up response.");
            }
        }

        var keyRecord = existingKey ?? new IdempotencyKeys(
            key: normalizedKey,
            walletId: request.WalletId,
            endpoint: CreateTopUpEndpoint,
            requestHash: requestHash,
            expiresAtUtc: DateTime.UtcNow.AddHours(24)
        );

        if (existingKey is null) await idempotencyKeyRepository.AddAsync(keyRecord, cancellationToken);

        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            throw new InvalidOperationException("Duplicate concurrent request detected.");
        }

        await using var dbTx = await unitOfWork.BeginTransactionAsync(cancellationToken);

        try
        {
            var transaction = new Transactions(
                referenceNo: Guid.NewGuid().ToString("N"),
                receiverWalletId: request.WalletId,
                amount: request.Amount,
                type: TransactionType.TOPUP,
                status: TransactionStatus.PENDING,
                description: "Wallet Top Up",
                idempotencyKey: normalizedKey,
                idempotencyRequestHash: requestHash
            );

            await transactionRepository.AddAsync(transaction, cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            var topUp = new TopUpRequests(
                transactionId: transaction.Id,
                walletId: request.WalletId,
                paymentMethodId: request.PaymentMethodId,
                amount: request.Amount,
                expiresAtUtc: DateTime.UtcNow.AddMinutes(30)
            );

            await topUpRequestRepository.AddAsync(topUp, cancellationToken);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            var response = MapToResponse(topUp);

            var responseJson = JsonSerializer.Serialize(response);

            keyRecord.MarkCompleted(201, responseJson);
            idempotencyKeyRepository.Update(keyRecord);

            await unitOfWork.SaveChangesAsync(cancellationToken);
            await dbTx.CommitAsync(cancellationToken);

            _logger.LogInformation("TopUp request created successfully. Topup Id {TopUpId}, TransactionId {TransactionId}", topUp.Id, transaction.Id);

            return response;
        }
        catch
        {
            await dbTx.RollbackAsync(cancellationToken);

            keyRecord.MarkFailed();

            idempotencyKeyRepository.Update(keyRecord);

            await unitOfWork.SaveChangesAsync(cancellationToken);

            throw;
        }
    }

    public async Task<int> ExpirePendingAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var expiredItems = await topUpRequestRepository.GetExpiredPendingAsync(now, cancellationToken);

        if (expiredItems.Count == 0) return 0;

        foreach (var item in expiredItems)
        {
            item.Expire(now);
            topUpRequestRepository.Update(item);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        return expiredItems.Count;
    }

    public async Task<List<TopUpResponseDto>> GetAllAsync(CancellationToken cancellationToken)
    {
        var items = await topUpRequestRepository.GetAllAsync(cancellationToken);

        return [.. items.Select(MapToResponse)];
    }

    public async Task<TopUpResponseDto?> GetByIdAsync(long id, CancellationToken cancellationToken)
    {
        var item = await topUpRequestRepository.GetByIdAsync(id, cancellationToken);

        return item is null ? null : MapToResponse(item);
    }

    public async Task<List<TopUpResponseDto>> GetByWalletIdAsync(long walletId, CancellationToken cancellationToken)
    {
        var items = await topUpRequestRepository.GetByWalletIdAsync(walletId, cancellationToken);

        return [.. items.Select(MapToResponse)];
    }

    // Helper
    private static TopUpResponseDto MapToResponse(TopUpRequests requests) => new()
    {
        Id = requests.Id,
        TransactionId = requests.TransactionId,
        WalletId = requests.WalletId,
        PaymentMethodId = requests.PaymentMethodId,
        Amount = requests.Amount,
        Status = requests.Status.ToString(),
        ProviderReference = requests.ProviderReference,
        CreatedAtUtc = requests.CreatedAtUtc,
        ExpiresAtUtc = requests.ExpiresAtUtc,
        PaidAtUtc = requests.PaidAtUtc
    };

    private static string ComputeHash(string input)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(input));

        return Convert.ToHexString(bytes);
    }
}
