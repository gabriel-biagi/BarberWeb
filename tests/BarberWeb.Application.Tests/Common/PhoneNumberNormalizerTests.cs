using BarberWeb.Application.Common;
using Xunit;

namespace BarberWeb.Application.Tests.Common
{
    public class PhoneNumberNormalizerTests
    {
        [Theory]
        [InlineData("67999999999", "+5567999999999")]
        [InlineData("(67) 99999-9999", "+5567999999999")]
        [InlineData("+55 (67) 99999-9999", "+5567999999999")]
        [InlineData("5567999999999", "+5567999999999")]
        [InlineData("55999999999", "+5555999999999")] // DDD 55 sem código do país
        [InlineData("+1 415 555 1234", "+14155551234")] // Estrangeiro não vira brasileiro
        [InlineData("123", "+123")]
        [InlineData(null, "")]
        [InlineData("   ", "")]
        [InlineData("() -", "")]
        public void Normalize_ShouldReturnInternationalFormat(string? input, string expected)
        {
            Assert.Equal(expected, PhoneNumberNormalizer.Normalize(input));
        }
    }
}
