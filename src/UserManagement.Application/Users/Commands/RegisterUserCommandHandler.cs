using System;
using System.Linq;
using UserManagement.Application.Common.Mediator;
using UserManagement.Application.Exceptions;
using UserManagement.Domain;
using UserManagement.Domain.Common;
using UserManagement.Domain.Errors;
using UserManagement.Domain.Repositories;

namespace UserManagement.Application.Users.Commands.RegisterUser;

public class RegisterUserCommandHandler : IRequestHandler<RegisterUserCommand, Result<Guid, ValidationError[]>>
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public RegisterUserCommandHandler(IUserRepository userRepository, IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public async Task<Result<Guid, ValidationError[]>> Handle(RegisterUserCommand request, CancellationToken cancellationToken)
    {
        var errors = new List<ValidationError>();

        // Validate Email value-object using TryCreate
        var emailResult = Email.TryCreate(request.Email);
        if (!emailResult.IsSuccess)
            errors.Add(new ValidationError(emailResult.Error!.Code, emailResult.Error.Detail));

        // Document value-object (simple)
        var document = new Document(request.DocumentNumber);

        if (await _userRepository.ExistsByDocumentAsync(document, cancellationToken))
            errors.Add(new ValidationError(BusinessErrorCode.ExistingDocumentNumber, document.NumberDocument));

        if (await _userRepository.ExistsByEmailAsync(emailResult.IsSuccess ? emailResult.Value! : new Email(""), cancellationToken))
            errors.Add(new ValidationError(BusinessErrorCode.ExistingEmail, request.Email));

        // Try create User using TryCreate
        if (emailResult.IsSuccess)
        {
            var createResult = User.TryCreate(
                new FullName(request.Name, request.LastName, request.SecondLastName),
                document,
                emailResult.Value!,
                request.BirthDate);

            if (!createResult.IsSuccess)
                errors.Add(new ValidationError(createResult.Error!.Code, createResult.Error.Detail));
            else
            {
                if (errors.Any())
                    return Result<Guid, ValidationError[]>.Fail(errors.ToArray());

                var user = createResult.Value!;
                await _userRepository.AddAsync(user, cancellationToken);
                await _unitOfWork.SaveChangesAsync(cancellationToken);

                return Result<Guid, ValidationError[]>.Ok(user.Id);
            }
        }

        return Result<Guid, ValidationError[]>.Fail(errors.ToArray());
    }
}