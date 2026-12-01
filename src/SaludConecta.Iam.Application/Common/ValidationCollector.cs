using SaludConecta.Iam.Application.Exceptions;
using SaludConecta.Iam.Domain.Common;

namespace SaludConecta.Iam.Application.Common;

/// <summary>Gathers every field error of a request so the user sees them all at once.</summary>
internal sealed class ValidationCollector
{
    private readonly Dictionary<string, List<string>> _errors = new(StringComparer.Ordinal);

    public void Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var messages))
        {
            messages = [];
            _errors[field] = messages;
        }

        messages.Add(message);
    }

    /// <summary>Runs a value-object factory; on a domain validation error, records it and returns default.</summary>
    public T? Capture<T>(Func<T> factory)
    {
        try
        {
            return factory();
        }
        catch (DomainValidationException exception)
        {
            Add(exception.Field, exception.Message);
            return default;
        }
    }

    public void ThrowIfAny()
    {
        if (_errors.Count > 0)
        {
            throw new RequestValidationException(_errors.ToDictionary(pair => pair.Key, pair => pair.Value.ToArray()));
        }
    }
}
