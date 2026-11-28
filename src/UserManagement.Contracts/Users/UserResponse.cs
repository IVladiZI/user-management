using UserManagement.Domain.Enums;

namespace UserManagement.Contracts.Users;

public record UserResponse(
    Guid Id,
    string FirstName,
    string LastName,
    string SecondLastName,
    string DocumentNumber,
    string Email,
    DateOnly BirthDate,
    UserStatus Status);