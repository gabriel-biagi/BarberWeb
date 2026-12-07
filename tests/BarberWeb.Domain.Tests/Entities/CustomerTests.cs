using BarberWeb.Domain.Entities;
using BarberWeb.Domain.Exception;
using Xunit;

namespace BarberWeb.Domain.Tests.Entities
{
    public class CustomerTests
    {
        private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

        private static Customer PersistedCustomer(int id = 42)
            => new("Maria Souza", "maria@email.com", "+5511988887777") { Id = id };

        [Fact]
        public void Update_WithValidData_ShouldReplaceFields()
        {
            var customer = PersistedCustomer();

            customer.Update("Maria Lima", "lima@email.com", "+5511977776666");

            Assert.Equal("Maria Lima", customer.Name);
            Assert.Equal("lima@email.com", customer.Email);
            Assert.Equal("+5511977776666", customer.PhoneNumber);
        }

        [Theory]
        [InlineData("Ab", "lima@email.com", "+5511977776666")]
        [InlineData("Maria Lima", "a@b", "+5511977776666")]
        [InlineData("Maria Lima", "lima@email.com", "123")]
        public void Update_WithInvalidData_ShouldThrowAndChangeNothing(string name, string email, string phone)
        {
            var customer = PersistedCustomer();

            Assert.Throws<InvalidInputException>(() => customer.Update(name, email, phone));

            Assert.Equal("Maria Souza", customer.Name);
            Assert.Equal("maria@email.com", customer.Email);
            Assert.Equal("+5511988887777", customer.PhoneNumber);
        }

        [Fact]
        public void Deactivate_ShouldKeepNameAndAnonymizeContacts()
        {
            var customer = PersistedCustomer();

            customer.Deactivate(Now);

            Assert.True(customer.IsDeleted);
            Assert.Equal(Now, customer.DeletedAt);
            Assert.Equal("Maria Souza", customer.Name);
            Assert.Equal("deleted-42@removed.invalid", customer.Email);
            Assert.Equal("0000000000042", customer.PhoneNumber);
        }

        [Fact]
        public void Deactivate_WhenAlreadyDeactivated_ShouldThrow()
        {
            var customer = PersistedCustomer();
            customer.Deactivate(Now);

            Assert.Throws<BusinessException>(() => customer.Deactivate(Now));
        }

        [Fact]
        public void Deactivate_WhenNotPersisted_ShouldThrow()
        {
            var customer = PersistedCustomer(0);

            Assert.Throws<InvalidOperationException>(() => customer.Deactivate(Now));
        }
    }
}
