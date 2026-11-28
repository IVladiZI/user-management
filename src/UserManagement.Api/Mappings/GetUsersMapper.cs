using UserManagement.Application.Users.Queries.GetUsers;
using UserManagement.Contracts.Users;

namespace UserManagement.Api.Mappings;

public static class GetUsersMapper
{
    public static IReadOnlyCollection<UserResponse> ToResponse(
        this IReadOnlyCollection<GetUsersResult> users)
    {
        return [.. users
            .Select(user => new UserResponse(
                user.Id,
                user.FirstName,
                user.LastName,
                user.SecondLastName,
                user.DocumentNumber,
                user.Email,
                user.BirthDate,
                user.Status.ToString()))];
    }
}