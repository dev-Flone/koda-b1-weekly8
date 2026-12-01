using EWallet.Application.Interfaces;
using EWallet.Domain.Entities;
using EWallet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EWallet.Infrastructure.Repositories;

public class IdempotencyKeyRepository(AppDbContext context) : IIdempotencyKeyRepository
{
    private readonly AppDbContext _context = context;
    public async Task<IdempotencyKeys?> GetAsync(long walletId, string key, string endpoint, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;

        var normalizedKey = key.Trim();

        return await _context.IdempotencyKeys.FirstOrDefaultAsync(x => x.WalletId == walletId && x.Key == key && x.Endpoint == endpoint, cancellationToken);
    }

    public async Task AddAsync(IdempotencyKeys keys, CancellationToken cancellationToken)
    {
        await _context.IdempotencyKeys.AddAsync(keys, cancellationToken);
    }

    public void Update(IdempotencyKeys keys)
    {
        _context.IdempotencyKeys.Update(keys);
    }
}
