namespace BarberWeb.Application.Common;

/// <summary>
/// Formata telefones para o padrão internacional (+5567999999999). Não valida.
/// </summary>
public static class PhoneNumberNormalizer
{
    private const string BrazilCountryCode = "55";

    public static string Normalize(string? phoneNumber)
    {
        if (string.IsNullOrWhiteSpace(phoneNumber))
            return string.Empty;

        var digits = new string(phoneNumber.Where(char.IsAsciiDigit).ToArray());
        if (digits.Length == 0)
            return string.Empty;


        var isNational = !phoneNumber.TrimStart().StartsWith('+') && digits.Length is 10 or 11;

        return isNational ? $"+{BrazilCountryCode}{digits}" : $"+{digits}";
    }
}
