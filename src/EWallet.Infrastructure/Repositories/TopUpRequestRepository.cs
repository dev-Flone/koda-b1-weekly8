using EWallet.Infrastructure.Persistence;
using EWallet.Domain.Enums;
using EWallet.Domain.Entities;
using EWallet.Application.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EWallet.Infrastructure.Repositories;

public sealed class TopUpRequestRepository(AppDbContext context, ILogger<TopUpRequestRepository> logger) : ITopUpRequestRepository
{
    private readonly AppDbContext _context = context;
    private readonly ILogger<TopUpRequestRepository> _logger = logger;
    public async Task<List<TopUpRequests>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await _context.TopUpRequests
                .AsNoTracking()
                .OrderByDescending(tr => tr.CreatedAtUtc)
                .ToListAsync(cancellationToken);
    }

    public async Task<TopUpRequests?> GetByIdAsync(long id, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Querying top up detail for {id}", id);

        var topup = await _context.TopUpRequests
                        .AsNoTracking()
                        .Include(tr => tr.Wallet)
                        .ThenInclude(w => w.TopUpRequests)
                        .FirstOrDefaultAsync(tr => tr.WalletId == id, cancellationToken);

        return topup;
    }

    public async Task<TopUpRequests?> GetByProviderReferenceAsync(string providerReference, CancellationToken cancellationToken)
    {
        return await _context.TopUpRequests.FirstOrDefaultAsync(tr => tr.ProviderReference == providerReference, cancellationToken);
    }

    public async Task<List<TopUpRequests>> GetByStatus(TopUpRequestStatus status, CancellationToken cancellationToken)
    {
        return await _context.TopUpRequests
                .AsNoTracking()
                .Where(tr => tr.Status == status)
                .OrderByDescending(tr => tr.CreatedAtUtc)
                .ToListAsync(cancellationToken);
    }

    public async Task<TopUpRequests?> GetByTransactionIdAsync(long transactionId, CancellationToken cancellationToken)
    {
        return await _context.TopUpRequests.FirstOrDefaultAsync(tr => tr.TransactionId == transactionId, cancellationToken);
    }

    public async Task<List<TopUpRequests>> GetByWalletIdAsync(long walletId, CancellationToken cancellationToken)
    {
        return await _context.TopUpRequests
                .AsNoTracking()
                .Where(tr => tr.WalletId == walletId)
                .OrderByDescending(tr => tr.CreatedAtUtc)
                .ToListAsync(cancellationToken);
    }


    // METHODS
    public async Task AddAsync(TopUpRequests request, CancellationToken cancellationToken)
    {
        await _context.TopUpRequests.AddAsync(request, cancellationToken);
    }

    public void Update(TopUpRequests request)
    {
        _context.TopUpRequests.Update(request);
    }

    public async Task<List<TopUpRequests>> GetExpiredPendingAsync(DateTime utcNow, CancellationToken cancellationToken)
    {
        return await _context.TopUpRequests
            .Where(tr =>
                tr.Status == TopUpRequestStatus.PENDING &&
                tr.ExpiresAtUtc.HasValue &&
                tr.ExpiresAtUtc.Value <= utcNow)
            .ToListAsync(cancellationToken);

    }
}


