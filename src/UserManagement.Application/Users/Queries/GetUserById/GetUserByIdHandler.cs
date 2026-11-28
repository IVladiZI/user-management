using System.Net.NetworkInformation;
using UserManagement.Application.Common.Mediator;
using UserManagement.Domain.Errors;
using UserManagement.Domain.Exceptions;
using UserManagement.Domain.Repositories;

namespace UserManagement.Application.Users.Queries.GetUserById;

public sealed class GetUserByIdHandler : IRequestHandler<GetUserByIdQuery, GetUserByIdResult?>
{
    private readonly IUserRepository _repository;

    public GetUserByIdHandler(IUserRepository repository) => _repository = repository;

    public async Task<GetUserByIdResult?> Handle(GetUserByIdQuery request, CancellationToken ct)
    {
        var user = await _repository.GetByIdAsync(request.Id, ct);
        return user is null
            ? throw new BusinessException(BusinessErrorCode.UserNotFound, request.Id)
            : new GetUserByIdResult(
            user.Id,
            user.FirstName,
            user.LastName,
            user.SecondLastName,
            user.Document.NumberDocument,
            user.Email.Value,
            user.BirthDate,
            user.Status
        );
    }
}