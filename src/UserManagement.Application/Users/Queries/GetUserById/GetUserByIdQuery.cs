using UserManagement.Application.Common.Mediator;

namespace UserManagement.Application.Users.Queries.GetUserById;

public record GetUserByIdQuery(Guid Id) : IRequest<GetUserByIdResult?>;