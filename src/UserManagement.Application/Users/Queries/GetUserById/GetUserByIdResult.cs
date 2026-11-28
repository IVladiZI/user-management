using UserManagement.Domain.Enums;

namespace UserManagement.Application.Users.Queries.GetUserById;

public record GetUserByIdResult(
    Guid Id,
    string FirstName,
    string LastName,
    string SecondLastName,
    string DocumentNumber,
    string Email,
    DateOnly BirthDate,
    UserStatus Status);