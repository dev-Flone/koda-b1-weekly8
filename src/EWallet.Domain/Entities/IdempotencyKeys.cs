using System.ComponentModel.DataAnnotations;
using EWallet.Domain.Enums;
using Microsoft.AspNetCore.Diagnostics;

namespace EWallet.Domain.Entities;

public class IdempotencyKeys(string key, long walletId, string endpoint, string requestHash, DateTime expiresAtUtc)
{
    public long Id { get; private set; }
    [Required, StringLength(128)] public string Key { get; private set; } = ValidateKey(key);
    public long WalletId { get; private set; } = walletId;
    [Required, StringLength(64)] public string Endpoint { get; private set; } = endpoint;
    [Required, StringLength(150)] public string RequestHash { get; private set; } = requestHash;
    [Required, StringLength(28)] public IdempotencyStatus Status { get; private set; } = IdempotencyStatus.PROCESSING;
    public int? ResponseStatusCode { get; private set; }
    public string? ResponseBody { get; private set; }
    [Required] public DateTime CreatedAtUtc { get; private set; } = DateTime.UtcNow;
    [Required] public DateTime ExpiresAtUtc { get; private set; } = expiresAtUtc;
    public DateTime? CompletedAtUtc { get; private set; }
    [Timestamp] public byte[] RowVersion { get; private set; } = [];

    public Wallets Wallets { get; private set; } = null!;

    public void MarkCompleted(int statusCode, string? responseBody)
    {
        if (Status != IdempotencyStatus.PROCESSING) throw new InvalidOperationException("Only processing idempotency keys can be mark completed.");

        ResponseStatusCode = statusCode;
        ResponseBody = responseBody;
        Status = IdempotencyStatus.COMPLETED;
        CompletedAtUtc = DateTime.UtcNow;
    }

    public void MarkFailed(int? statusCOde = null, string? responseBody = null)
    {
        if (Status != IdempotencyStatus.PROCESSING) throw new InvalidOperationException("Only processing idempotency keys can be mark failed.");

        ResponseStatusCode = statusCOde;
        ResponseBody = responseBody;
        Status = IdempotencyStatus.FAILED;
        CompletedAtUtc = DateTime.UtcNow;
    }

    public bool IsExpired(DateTime utcNow) => utcNow >= ExpiresAtUtc;

    public static string ValidateKey(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) throw new ArgumentException("Idempotency key is required.", nameof(key));

        return key.Trim();
    }
}
