using UserManagement.Application.Users.Queries.GetUserById;
using UserManagement.Contracts.Users;

namespace UserManagement.Api.Mappings;

internal static class UserResponseMapper
{
    public static UserResponse ToContract(this GetUserByIdResult result) =>
        new(
            result.Id,
            result.FirstName,
            result.LastName,
            result.SecondLastName,
            result.DocumentNumber,
            result.Email,
            result.BirthDate,
            result.Status.ToString()
        );
}