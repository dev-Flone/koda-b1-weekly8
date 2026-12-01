namespace EWallet.Domain.Exceptions;

public sealed class IdempotencyConflictException(string message) : Exception(message)
{
}
