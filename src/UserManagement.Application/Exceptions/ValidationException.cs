using UserManagement.Domain.Errors;

namespace UserManagement.Application.Exceptions;
public sealed record ValidationError(BusinessErrorCode Code, string? Detail);
public class ValidationException : Exception
{
    public IReadOnlyCollection<ValidationError> Errors { get; }

    public ValidationException(IEnumerable<ValidationError> errors)
        : base(string.Join("; ", errors.Select(e => $"{e.Code}: {e.Detail}")))
    {
        Errors = errors.ToList().AsReadOnly();
    }
}