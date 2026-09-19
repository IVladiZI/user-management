using System.Text.RegularExpressions;
using UserManagement.Domain.Errors;
using UserManagement.Domain.Exceptions;
using UserManagement.Domain.Common;

public partial record Email
{
    public const int MaxLength = 254;
    public string Value { get; }

    // existing ctor (keeps throwing for compatibility/tests)
    public Email(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || !EmailRegex().IsMatch(value))
            throw new BusinessException(BusinessErrorCode.InvalidEmailFormat, value);

        if (value.Length > MaxLength)
            throw new BusinessException(BusinessErrorCode.InvalidEmailSize, value);

        Value = value;
    }

    // New: TryCreate to avoid exceptions
    public static Result<Email, DomainError> TryCreate(string value)
    {
        if (string.IsNullOrWhiteSpace(value) || !EmailRegex().IsMatch(value))
            return Result<Email, DomainError>.Fail(new DomainError(BusinessErrorCode.InvalidEmailFormat, value));

        if (value.Length > MaxLength)
            return Result<Email, DomainError>.Fail(new DomainError(BusinessErrorCode.InvalidEmailSize, value));

        return Result<Email, DomainError>.Ok(new Email(value));
    }

    [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$")]
    private static partial Regex EmailRegex();
}