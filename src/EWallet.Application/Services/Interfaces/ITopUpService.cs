using EWallet.Application.Common;
using EWallet.Application.Dtos.TopUps;

namespace EWallet.Application.Services.Interfaces;

public interface ITopUpService
{
    Task<List<TopUpResponseDto>> GetAllAsync(CancellationToken cancellationToken);
    Task<TopUpResponseDto?> GetByIdAsync(long id, CancellationToken cancellationToken);
    Task<List<TopUpResponseDto>> GetByWalletIdAsync(long walletId, CancellationToken cancellationToken);
    Task<TopUpResponseDto> CreateAsync(CreateTopUpRequest request, string? idempotencyKey, CancellationToken cancellationToken); // Add Idempotency
    Task<Result<TopUpResponseDto>> ConfirmAsync(long id, CancellationToken cancellationToken);
    Task<int> ExpirePendingAsync(CancellationToken cancellationToken);
}


