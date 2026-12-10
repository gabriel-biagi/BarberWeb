using BarberWeb.Application.Common;
using BarberWeb.Application.Common.Interfaces;
using BarberWeb.Application.DTOs.Request;
using BarberWeb.Application.Services;
using BarberWeb.Application.Tests.Builders;
using BarberWeb.Domain.Entities;
using BarberWeb.Domain.Exception;
using BarberWeb.Domain.Interfaces;
using Moq;
using Xunit;

namespace BarberWeb.Application.Tests.Services
{
    public class CustomerServiceTests
    {
        private static readonly DateTimeOffset Now = new(2026, 11, 30, 12, 0, 0, TimeSpan.Zero);

        private readonly Mock<ICustomerRepository> _repository = new();
        private readonly Mock<ISchedulingHoursRepository> _schedulingRepository = new();
        private readonly Mock<IDateTimeProvider> _dateTimeProvider = new();
        private readonly CustomerService _service;

        public CustomerServiceTests()
        {
            _dateTimeProvider.Setup(p => p.GetCurrentInstant()).Returns(Now);
            _service = new CustomerService(_repository.Object, _schedulingRepository.Object, _dateTimeProvider.Object);
        }

        private static CustomerRequest Request() => new()
        {
            Name = "Ana Souza",
            Email = "ana@email.com",
            PhoneNumber = "(11) 95555-4444"
        };

        private Customer GivenCustomer(int appointmentCount, out List<SchedulingHours> appointments)
        {
            var customer = TestEntities.Customer(7);
            var offering = TestEntities.Offering(
                TestEntities.Professional(), TestEntities.Service(), TimeSpan.FromMinutes(30));

            appointments = Enumerable.Range(1, appointmentCount)
                .Select(i => TestEntities.Scheduling(customer, offering, Now.AddDays(i), Now.AddDays(i).AddMinutes(30)))
                .ToList();

            _repository.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(customer);
            _schedulingRepository.Setup(r => r.GetFutureActiveByCustomerAsync(7, Now)).ReturnsAsync(appointments);
            return customer;
        }

        [Fact]
        public async Task GetByIdAsync_WhenCustomerDoesNotExist_ShouldReturnNotFound()
        {
            var result = await _service.GetByIdAsync(1);

            Assert.Equal(ErrorType.NotFound, result.Error.Type);
        }

        [Fact]
        public async Task GetByEmailAsync_ShouldTrimEmailAndReturnCustomer()
        {
            var customer = TestEntities.Customer(3);
            _repository.Setup(r => r.GetByEmailAsync("cliente3@email.com")).ReturnsAsync(customer);

            var result = await _service.GetByEmailAsync("  cliente3@email.com ");

            Assert.True(result.IsSuccess);
            Assert.Equal(3, result.Value.Id);
        }

        [Fact]
        public async Task GetByEmailAsync_WhenCustomerDoesNotExist_ShouldReturnNotFound()
        {
            var result = await _service.GetByEmailAsync("ninguem@email.com");

            Assert.Equal(ErrorType.NotFound, result.Error.Type);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public async Task GetByEmailAsync_WithBlankEmail_ShouldReturnInvalidEntry(string email)
        {
            var result = await _service.GetByEmailAsync(email);

            Assert.Equal(ErrorType.InvalidEntry, result.Error.Type);
            _repository.Verify(r => r.GetByEmailAsync(It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task CreateAsync_ShouldNormalizePhoneBeforePersisting()
        {
            _repository.Setup(r => r.CreateAsync(It.IsAny<Customer>())).ReturnsAsync((Customer c) => c);

            var result = await _service.CreateAsync(Request());

            Assert.True(result.IsSuccess);
            _repository.Verify(r => r.CreateAsync(It.Is<Customer>(c => c.PhoneNumber == "+5511955554444")), Times.Once);
        }

        [Fact]
        public async Task CreateAsync_WhenDuplicated_ShouldReturnConflict()
        {
            _repository.Setup(r => r.CreateAsync(It.IsAny<Customer>()))
                .ThrowsAsync(new UniqueConstraintViolationException("Duplicate key", null!));

            var result = await _service.CreateAsync(Request());

            Assert.Equal(ErrorType.Conflict, result.Error.Type);
        }

        [Fact]
        public async Task UpdateAsync_WithValidRequest_ShouldUpdateAndPersist()
        {
            var customer = GivenCustomer(0, out _);

            var result = await _service.UpdateAsync(7, Request());

            Assert.True(result.IsSuccess);
            Assert.Equal("ana@email.com", result.Value.Email);
            Assert.Equal("+5511955554444", customer.PhoneNumber);
            _repository.Verify(r => r.UpdateAsync(customer), Times.Once);
        }

        [Fact]
        public async Task UpdateAsync_WhenCustomerDoesNotExist_ShouldReturnNotFound()
        {
            var result = await _service.UpdateAsync(1, Request());

            Assert.Equal(ErrorType.NotFound, result.Error.Type);
            _repository.Verify(r => r.UpdateAsync(It.IsAny<Customer>()), Times.Never);
        }

        [Fact]
        public async Task UpdateAsync_WhenDuplicated_ShouldReturnConflict()
        {
            GivenCustomer(0, out _);
            _repository.Setup(r => r.UpdateAsync(It.IsAny<Customer>()))
                .ThrowsAsync(new UniqueConstraintViolationException("Duplicate key", null!));

            var result = await _service.UpdateAsync(7, Request());

            Assert.Equal(ErrorType.Conflict, result.Error.Type);
        }

        [Fact]
        public async Task DeleteAsync_WithFutureAppointmentsAndNoConfirmation_ShouldChangeNothing()
        {
            var customer = GivenCustomer(2, out var appointments);

            var result = await _service.DeleteAsync(7);

            Assert.Equal(ErrorType.BusinessRule, result.Error.Type);
            Assert.Null(customer.DeletedAt);
            Assert.All(appointments, a => Assert.False(a.IsCanceled));
            _repository.Verify(r => r.DeactivateAsync(It.IsAny<Customer>(), It.IsAny<IReadOnlyCollection<SchedulingHours>>()), Times.Never);
        }

        [Fact]
        public async Task DeleteAsync_WithConfirmation_ShouldCancelAppointmentsAndDeactivate()
        {
            var customer = GivenCustomer(2, out var appointments);

            var result = await _service.DeleteAsync(7, confirmCancellation: true);

            Assert.True(result.IsSuccess);
            Assert.Equal(Now, customer.DeletedAt);
            Assert.All(appointments, a => Assert.Equal(CancellationReason.CustomerDeactivated, a.CancellationReason));
            _repository.Verify(r => r.DeactivateAsync(customer, appointments), Times.Once);
        }
    }
}
