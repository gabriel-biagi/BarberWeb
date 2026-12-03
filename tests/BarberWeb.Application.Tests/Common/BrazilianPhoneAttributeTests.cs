using BarberWeb.Application.Common;
using Xunit;

namespace BarberWeb.Application.Tests.Common
{
    public class BrazilianPhoneAttributeTests
    {
        private readonly BrazilianPhoneAttribute _attribute = new();

        [Theory]
        [InlineData(null)] // Obrigatoriedade é do [Required]
        [InlineData("67999999999")]
        [InlineData("(67) 99999-9999")]
        [InlineData("+55 67 99999.9999")]
        public void IsValid_WithAcceptedInput_ShouldReturnTrue(string? input)
        {
            Assert.True(_attribute.IsValid(input));
        }

        [Theory]
        [InlineData("")]
        [InlineData("abc67999999999")]
        [InlineData("67+999999999")]
        [InlineData("67999999999\n")]
        [InlineData("(67) 3333-4444")] // Fixo
        [InlineData("+1 415 555 1234")]
        public void IsValid_WithRejectedInput_ShouldReturnFalse(string input)
        {
            Assert.False(_attribute.IsValid(input));
        }
    }
}
