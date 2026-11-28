using UserManagement.Domain.Enums;

namespace UserManagement.Application.Users.Queries.GetUsers;

public sealed record GetUsersResult(
    Guid Id,
    string FirstName,
    string LastName,
    string SecondLastName,
    string DocumentNumber,
    string Email,
    DateOnly BirthDate,
    UserStatus Status);