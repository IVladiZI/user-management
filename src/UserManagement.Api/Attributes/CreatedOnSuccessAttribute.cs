namespace UserManagement.Api.Attributes;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class CreatedOnSuccessAttribute : Attribute
{
    public string ActionName { get; }

    public CreatedOnSuccessAttribute(string actionName)
    {
        ActionName = actionName;
    }
}