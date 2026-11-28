using UserManagement.Application.Common.Mediator;

namespace UserManagement.Application.Users.Queries.GetUsers;

public sealed record GetUsersQuery: IRequest<IReadOnlyCollection<GetUsersResult>>;