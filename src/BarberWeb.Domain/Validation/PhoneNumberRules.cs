using System.Text.RegularExpressions;

namespace BarberWeb.Domain.Validation;

/// <summary>
/// Regra única de telefone: celular brasileiro no padrão internacional, ex.: +5567999999999.
/// </summary>
public static partial class PhoneNumberRules
{

    [GeneratedRegex(@"^\+55[1-9]{2}9[0-9]{8}\z")]
    private static partial Regex BrazilianMobile();

    public static bool IsValid(string? phoneNumber)
        => phoneNumber is not null && BrazilianMobile().IsMatch(phoneNumber);
}
