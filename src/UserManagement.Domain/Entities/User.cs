using UserManagement.Domain.Common;
using UserManagement.Domain.Errors;
using UserManagement.Domain.Exceptions;

namespace UserManagement.Domain;

public class User
{
    public Guid Id { get; private set; }
    public FullName FullName { get; private set; } = null!;
    public Document Document { get; private set; } = null!;
    public Email Email { get; private set; } = null!;
    public DateOnly BirthDate { get; private set; }

    // Constructor sin parámetros para EF Core
    private User() { }

    private User(FullName fullName, Document document, Email email, DateOnly birthDate)
    {
        Id = Guid.NewGuid();
        FullName = fullName;
        Document = document;
        Email = email;
        BirthDate = birthDate;
    }

    public static User Create(FullName fullName, Document document, Email email, DateOnly birthDate)
    {
        if (!ValidateAge(birthDate))
            throw new BusinessException(BusinessErrorCode.InvalidAge);

        return new User(fullName, document, email, birthDate);
    }

    //TryCreate devuelve Result en vez de lanzar excepción
    public static Result<User, DomainError> TryCreate(
        FullName fullName, Document document, Email email, DateOnly birthDate)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var age = today.Year - birthDate.Year;
        if (birthDate > today.AddYears(-age)) age--;
        if (age < 18)
            return Result<User, DomainError>.Fail(new DomainError(BusinessErrorCode.InvalidAge, age.ToString()));

        return Result<User, DomainError>.Ok(new User(fullName, document, email, birthDate));
    }

    private static bool ValidateAge(DateOnly birthDate)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var age = today.Year - birthDate.Year;
        if (birthDate > today.AddYears(-age)) age--;
        return age >= 18;
    }
}