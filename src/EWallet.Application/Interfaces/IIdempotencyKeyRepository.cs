using EWallet.Domain.Entities;

namespace EWallet.Application.Interfaces;

public interface IIdempotencyKeyRepository
{
    Task<IdempotencyKeys?> GetAsync(long walletId, string key, string endpoint, CancellationToken cancellationToken);
    Task AddAsync(IdempotencyKeys keys, CancellationToken cancellationToken);
    void Update(IdempotencyKeys keys);
}
