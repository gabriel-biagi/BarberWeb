using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using BarberWeb.Domain.Validation;

namespace BarberWeb.Application.Common;


[AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
public sealed partial class BrazilianPhoneAttribute : ValidationAttribute
{

    [GeneratedRegex(@"^ *\+?[0-9 ().-]*\z")]
    private static partial Regex AllowedCharacters();

    public BrazilianPhoneAttribute()
        : base("Phone number must be a valid Brazilian mobile number.")
    {
    }

    public override bool IsValid(object? value)
    {
        if (value is null)
            return true;

        return value is string phoneNumber
            && AllowedCharacters().IsMatch(phoneNumber)
            && PhoneNumberRules.IsValid(PhoneNumberNormalizer.Normalize(phoneNumber));
    }
}
