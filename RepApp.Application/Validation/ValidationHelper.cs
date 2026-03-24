using RepApp.Domain.Exceptions;

namespace RepApp.Application.Validation;

/// <summary>
/// Helper class for collecting and throwing validation errors
/// </summary>
public class ValidationHelper
{
    private readonly Dictionary<string, List<string>> _errors = new();

    /// <summary>
    /// Add a validation error for a specific field
    /// </summary>
    public void AddError(string field, string message)
    {
        if (!_errors.ContainsKey(field))
        {
            _errors[field] = new List<string>();
        }
        _errors[field].Add(message);
    }

    /// <summary>
    /// Check if there are any validation errors
    /// </summary>
    public bool HasErrors => _errors.Any();

    /// <summary>
    /// Throw ValidationException if there are any errors
    /// </summary>
    public void ThrowIfHasErrors()
    {
        if (HasErrors)
        {
            var errorDict = _errors.ToDictionary(
                kvp => kvp.Key,
                kvp => kvp.Value.ToArray()
            );
            throw new ValidationException(errorDict);
        }
    }

    /// <summary>
    /// Validate that a field is not empty
    /// </summary>
    public void ValidateRequired(string field, string? value, string? customMessage = null)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            AddError(field, customMessage ?? $"{field} is required.");
        }
    }

    /// <summary>
    /// Validate that a Guid is not empty
    /// </summary>
    public void ValidateRequired(string field, Guid value, string? customMessage = null)
    {
        if (value == Guid.Empty)
        {
            AddError(field, customMessage ?? $"{field} is required.");
        }
    }

    /// <summary>
    /// Validate that a date meets a condition
    /// </summary>
    public void ValidateDate(string field, DateTime value, Func<DateTime, bool> condition, string message)
    {
        if (!condition(value))
        {
            AddError(field, message);
        }
    }

    /// <summary>
    /// Validate that a collection is not empty
    /// </summary>
    public void ValidateNotEmpty<T>(string field, ICollection<T>? collection, string? customMessage = null)
    {
        if (collection == null || collection.Count == 0)
        {
            AddError(field, customMessage ?? $"{field} must contain at least one item.");
        }
    }

    /// <summary>
    /// Validate a custom condition
    /// </summary>
    public void ValidateCondition(string field, bool condition, string message)
    {
        if (!condition)
        {
            AddError(field, message);
        }
    }
}
