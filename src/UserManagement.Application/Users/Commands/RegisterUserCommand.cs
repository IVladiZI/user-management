using UserManagement.Application.Common.Mediator;
using UserManagement.Application.Exceptions;
using UserManagement.Domain.Common;

namespace UserManagement.Application.Users.Commands.RegisterUser;

public sealed class RegisterUserCommand : IRequest<Result<Guid, ValidationError[]>>
{
    public string Name { get; init; } = null!;
    public string LastName { get; init; } = null!;
    public string SecondLastName { get; init; } = null!;
    public string DocumentNumber { get; init; } = null!;
    public string Email { get; init; } = null!;
    public DateOnly BirthDate { get; init; }
}