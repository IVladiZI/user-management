using UserManagement.Domain.Errors;

namespace UserManagement.Domain.Common;

public sealed record DomainError(BusinessErrorCode Code, string? Detail);