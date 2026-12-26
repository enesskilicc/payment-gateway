using System.Text.RegularExpressions;
using PSP.DOMAIN.Exceptions;

namespace PSP.DOMAIN;

internal static partial class Guard
{
    internal static string Required(string value, int maxLength, string errorCode, string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainValidationException(errorCode,
                errorMessage);

        var trimmedValue = value.Trim();

        if (trimmedValue.Length > maxLength)
            throw new DomainValidationException(errorCode,
                errorMessage);

        return trimmedValue;
    }

    internal static string? Optional(string? value, int maxLength, string errorCode, string errorMessage)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        string trimmedValue = value.Trim();

        if (trimmedValue.Length > maxLength)
            throw new DomainValidationException(errorCode, errorMessage);


        return trimmedValue;
    }

    [GeneratedRegex(@"^[A-Z]{2}$")]
    private static partial Regex CountryCodeRegex();

    internal static string CountryCode(string value, string errorCode, string errorMessage)
    {
        var cleanValue = Required(value, 2, errorCode, errorMessage).ToUpperInvariant();

        if (!CountryCodeRegex().IsMatch(cleanValue))
            throw new DomainValidationException(errorCode, errorMessage);

        return cleanValue;
    }
}
