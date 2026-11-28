using UserManagement.Domain.Common;
using UserManagement.Domain.Enums;
using UserManagement.Domain.Errors;

namespace UserManagement.Domain.Entities;

public class User
{
    public Guid Id { get; private set; }
    public string FirstName { get; private set; } = null!;
    public string LastName { get; private set; } = null!;
    public string SecondLastName { get; private set; } = null!;
    public Document Document { get; private set; } = null!;
    public Email Email { get; private set; } = null!;
    public DateOnly BirthDate { get; private set; }
    public UserStatus Status { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    // Constructor sin parámetros para EF Core
    private User() { }

    private User(string firstName, string lastName, string secondLastName, Document document, Email email, DateOnly birthDate)
    {
        Id = Guid.NewGuid();
        FirstName = firstName;
        LastName = lastName;
        SecondLastName = secondLastName;
        Document = document;
        Email = email;
        BirthDate = birthDate;
        Status = UserStatus.Active;
        CreatedAt = DateTimeOffset.UtcNow;
        UpdatedAt = null;
    }

    //TryCreate devuelve Result en vez de lanzar excepción
    public static Result<User, DomainError> TryCreate(
        string firstName, string lastName, string secondLastName, Document document, Email email, DateOnly birthDate)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var age = today.Year - birthDate.Year;

        if (birthDate > today.AddYears(-age)) age--;
        if (age < 18)
            return Result<User, DomainError>.Fail(new DomainError(BusinessErrorCode.InvalidAge, age.ToString()));

        return Result<User, DomainError>.Ok(new User(firstName, lastName, secondLastName, document, email, birthDate));
    }

    public void Activate()
    {
        if (Status == UserStatus.Active)
        {
            return;
        }

        Status = UserStatus.Active;
        UpdatedAt = DateTimeOffset.UtcNow;
    }

    public void Deactivate()
    {
        if (Status == UserStatus.Inactive)
        {
            return;
        }

        Status = UserStatus.Inactive;
        UpdatedAt = DateTimeOffset.UtcNow;
    }
}