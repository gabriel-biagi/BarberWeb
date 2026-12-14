using BarberWeb.Domain.Entities;
using BarberWeb.Domain.Exception;
using Xunit;

namespace BarberWeb.Domain.Tests.Entities
{
    public class ProfessionalServiceOfferingTests
    {
        private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

        private static ProfessionalServiceOffering NewOffering()
            => new(
                new Professional("João Silva", "joao@email.com", "+5511988887777") { Id = 1 },
                new Service("Corte", "Corte de cabelo masculino") { Id = 2 },
                50m,
                TimeSpan.FromMinutes(30));

        [Fact]
        public void Update_WithValidValues_ShouldReplacePriceAndTime()
        {
            var offering = NewOffering();

            offering.Update(80m, TimeSpan.FromMinutes(45));

            Assert.Equal(80m, offering.Price);
            Assert.Equal(TimeSpan.FromMinutes(45), offering.Time);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(0.001)]
        [InlineData(10000)]
        public void Update_WithInvalidPrice_ShouldThrowAndChangeNothing(double price)
        {
            var offering = NewOffering();

            Assert.Throws<InvalidInputException>(() => offering.Update((decimal)price, TimeSpan.FromMinutes(45)));

            Assert.Equal(50m, offering.Price);
            Assert.Equal(TimeSpan.FromMinutes(30), offering.Time);
        }

        [Fact]
        public void Update_WithInvalidDuration_ShouldThrowAndChangeNothing()
        {
            var offering = NewOffering();

            Assert.Throws<InvalidInputException>(() => offering.Update(80m, TimeSpan.Zero));

            Assert.Equal(50m, offering.Price);
            Assert.Equal(TimeSpan.FromMinutes(30), offering.Time);
        }

        [Fact]
        public void Update_WhenDeactivated_ShouldThrow()
        {
            var offering = NewOffering();
            offering.Deactivate(Now);

            Assert.Throws<BusinessException>(() => offering.Update(80m, TimeSpan.FromMinutes(45)));
        }

        [Fact]
        public void Deactivate_ShouldSetDeletedAt()
        {
            var offering = NewOffering();

            offering.Deactivate(Now);

            Assert.True(offering.IsDeleted);
            Assert.Equal(Now, offering.DeletedAt);
        }

        [Fact]
        public void Deactivate_WhenAlreadyDeactivated_ShouldThrowAndKeepOriginalDate()
        {
            var offering = NewOffering();
            offering.Deactivate(Now);

            Assert.Throws<BusinessException>(() => offering.Deactivate(Now.AddDays(1)));

            Assert.Equal(Now, offering.DeletedAt);
        }
    }
}
