namespace RepApp.Domain.ValueObjects;

public class Email : ValueObject
{
    public string Value { get; private set; }

    private Email(string value)
    {
        Value = value;
    }

    public static Email Crear(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new ArgumentException("Email es requerido", nameof(email));

        // Validación básica de formato
        if (!email.Contains("@") || !email.Contains("."))
            throw new ArgumentException("Formato de email inválido", nameof(email));

        return new Email(email.ToLowerInvariant());
    }

    protected override IEnumerable<object?> GetEqualityComponents()
    {
        yield return Value;
    }

    public override string ToString() => Value;

    // Implicit conversion to string for convenience
    public static implicit operator string(Email email) => email.Value;
}
