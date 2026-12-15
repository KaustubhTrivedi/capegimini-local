namespace Alms.SharedKernel;

/// <summary>A business rule was broken. Mapped to HTTP 400.</summary>
public class DomainException(string message) : Exception(message);

/// <summary>The requested entity does not exist. Mapped to HTTP 404.</summary>
public sealed class NotFoundException(string entityName, object key)
    : Exception($"{entityName} '{key}' was not found.");
