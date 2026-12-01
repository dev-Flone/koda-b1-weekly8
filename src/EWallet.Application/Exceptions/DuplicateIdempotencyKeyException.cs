namespace EWallet.Application.Exceptions;

public class DuplicateIdempotencyKeyException(string message) : Exception(message);
