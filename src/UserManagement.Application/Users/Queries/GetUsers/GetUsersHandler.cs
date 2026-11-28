using UserManagement.Application.Common.Mediator;
using UserManagement.Domain.Repositories;

namespace UserManagement.Application.Users.Queries.GetUsers;

public sealed class GetUsersHandler(IUserRepository userRepository) : IRequestHandler<GetUsersQuery,IReadOnlyCollection<GetUsersResult>>
{
    public async Task<IReadOnlyCollection<GetUsersResult>> Handle(GetUsersQuery request,CancellationToken cancellationToken)
    {
        var users = await userRepository.GetAllAsync(
            cancellationToken);

        return [.. users
            .Select(user => new GetUsersResult(
                user.Id,
                user.FirstName,
                user.LastName,
                user.SecondLastName,
                user.Document.NumberDocument,
                user.Email.Value,
                user.BirthDate,
                user.Status))];
    }
}