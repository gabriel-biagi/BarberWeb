using BarberWeb.Domain.Entities;
using BarberWeb.Domain.Exception;
using Xunit;

namespace BarberWeb.Domain.Tests.Entities
{
    public class ProfessionalTests
    {
        [Fact]
        public void Constructor_WithValidArguments_ShouldCreateProfessionalSuccessfully()
        {
            // Arrange & Act
            var professional = new Professional("João Silva", "joao@email.com", "+5511988887777");

            // Assert
            Assert.Equal("João Silva", professional.Name);
            Assert.Equal("joao@email.com", professional.Email);
            Assert.Equal("+5511988887777", professional.PhoneNumber);
        }

        [Theory]
        [InlineData("Ana")] // Limite mínimo exato (3 caracteres)
        [InlineData("ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxsdyz012345")] // Limite máximo exato (60 caracteres)
        public void Constructor_WithBoundaryValidName_ShouldCreateSuccessfully(string validName)
        {
            // Act & Assert
            var professional = new Professional(validName, "joao@email.com", "+5511988887777");
            Assert.Equal(validName, professional.Name);
        }

        [Theory]
        [InlineData("a@b.c")] // Limite mínimo exato (5 caracteres)
        [InlineData("abcdefghijklmnopqrstuvwxyz012345623789abcdefghijkl@email.com")] // Limite máximo exato (60 caracteres)
        public void Constructor_WithBoundaryValidEmail_ShouldCreateSuccessfully(string validEmail)
        {
            // Act & Assert
            var professional = new Professional("João Silva", validEmail, "+5511988887777");
            Assert.Equal(validEmail, professional.Email);
        }

        [Theory]
        [InlineData("+5511900000000")] // Menor DDD
        [InlineData("+5599999999999")] // Maior DDD
        [InlineData("+5555999999999")] // DDD 55, igual ao código do país
        public void Constructor_WithBoundaryValidPhoneNumber_ShouldCreateSuccessfully(string validPhone)
        {
            // Act & Assert
            var professional = new Professional("João Silva", "joao@email.com", validPhone);
            Assert.NotNull(professional);
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        [InlineData("Ab")] // Menor que 3 caracteres
        [InlineData("   ")] // Apenas espaços em branco
        [InlineData("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA")] // 61 caracteres (maior que 60)
        public void Constructor_WithInvalidName_ShouldThrowInvalidInputException(string? invalidName)
        {
            // Act & Assert
            var exception = Assert.Throws<InvalidInputException>(() => 
                new Professional(invalidName!, "joao@email.com", "+5511988887777"));

            Assert.Equal("Name must be between 3 and 60 characters.", exception.Message);
        }

        [Fact]
        public void Constructor_WithNameToLong_ShouldThrowInvalidInputException()
        {
            // Arrange
            var invalidName = new string('A', 61); // 61 caracteres (maior que 60)

            // Act & Assert
            var exception = Assert.Throws<InvalidInputException>(() => 
                new Professional(invalidName, "joao@email.com", "+5511988887777"));

            Assert.Equal("Name must be between 3 and 60 characters.", exception.Message);
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        [InlineData("a@b")] // Menor que 5 caracteres
        [InlineData("     ")] // Apenas espaços em branco
        public void Constructor_WithInvalidEmail_ShouldThrowInvalidInputException(string? invalidEmail)
        {
            // Act & Assert
            var exception = Assert.Throws<InvalidInputException>(() => 
                new Professional("João Silva", invalidEmail!, "+5511988887777"));

            Assert.Equal("Email must be between 5 and 60 characters.", exception.Message);
        }

        [Fact]
        public void Constructor_WithEmailTooLong_ShouldThrowInvalidInputException()
        {
            // Arrange
            var invalidEmail = new string('a', 51) + "@email.com"; // 61 caracteres no total (maior que 60)

            // Act & Assert
            var exception = Assert.Throws<InvalidInputException>(() => 
                new Professional("João Silva", invalidEmail, "+5511988887777"));

            Assert.Equal("Email must be between 5 and 60 characters.", exception.Message);
        }

        [Theory]
        [InlineData("")]
        [InlineData(null)]
        [InlineData("11988887777")] // Sem +55
        [InlineData("+55 (11) 98888-7777")] // Não normalizado
        [InlineData("+551133334444")] // Fixo
        [InlineData("+5501988887777")] // DDD com zero
        [InlineData("+5511888877777")] // Não começa com 9
        [InlineData("+551198888777")] // Um dígito a menos
        [InlineData("+55119888877770")] // Um dígito a mais
        [InlineData("+14155551234")] // Outro país
        [InlineData("+5511988887777\n")] // Quebra de linha no final
        public void Constructor_WithInvalidPhoneNumber_ShouldThrowInvalidInputException(string? invalidPhone)
        {
            // Act & Assert
            var exception = Assert.Throws<InvalidInputException>(() => 
                new Professional("João Silva", "joao@email.com", invalidPhone!));

            Assert.Equal("Phone Number must be a valid Brazilian mobile number.", exception.Message);
        }
    }
}