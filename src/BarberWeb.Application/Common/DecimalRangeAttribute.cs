using System.ComponentModel.DataAnnotations;

namespace BarberWeb.Application.Common;

public sealed class DecimalRangeAttribute : RangeAttribute
{
    public DecimalRangeAttribute(string minimum, string maximum)
        : base(typeof(decimal), minimum, maximum)
    {
        ParseLimitsInInvariantCulture = true;
    }
}