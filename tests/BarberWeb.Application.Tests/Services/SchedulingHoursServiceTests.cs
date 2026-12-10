using BarberWeb.Application.Common;
using BarberWeb.Application.Common.Interfaces;
using BarberWeb.Application.DTOs.Request;
using BarberWeb.Application.Services;
using BarberWeb.Application.Services.Interfaces;
using BarberWeb.Application.Tests.Builders;
using BarberWeb.Domain.Entities;
using BarberWeb.Domain.Exception;
using BarberWeb.Domain.Interfaces;
using Moq;

namespace BarberWeb.Application.Tests.Services;

/// <summary>
/// Testes de <see cref="SchedulingHoursService.CreateAsync"/>. O mock de <see cref="IDateTimeProvider"/>
/// simula o fuso UTC-4 da barbearia; a conversão real é coberta em DateTimeProviderTests.
/// </summary>
public class SchedulingHoursServiceTests
{
    private static readonly DateOnly Date = new(2026, 11, 30); // segunda-feira
    private static readonly TimeSpan BarbershopOffset = TimeSpan.FromHours(-4);
    private static readonly DateTimeOffset Now = new(2026, 11, 29, 12, 0, 0, TimeSpan.Zero);
    private const string Email = "cliente1@email.com";

    private readonly Mock<ISchedulingHoursRepository> _repository = new();
    private readonly Mock<IOpeningHoursService> _openingHours = new();
    private readonly Mock<ICustomerRepository> _customers = new();
    private readonly Mock<IProfessionalServiceOfferingRepository> _offerings = new();
    private readonly Mock<IDateTimeProvider> _dateTimeProvider = new();

    private readonly Professional _professional = TestEntities.Professional();
    private readonly Customer _customer = TestEntities.Customer();
    private readonly ProfessionalServiceOffering _offering;
    private readonly SchedulingHoursService _sut;

    public SchedulingHoursServiceTests()
    {
        _offering = TestEntities.Offering(_professional, TestEntities.Service(), TimeSpan.FromMinutes(30));

        _dateTimeProvider.Setup(p => p.GetCurrentInstant()).Returns(Now);
        _dateTimeProvider
            .Setup(p => p.ConvertLocalToUtc(It.IsAny<DateOnly>(), It.IsAny<TimeOnly>()))
            .Returns((DateOnly d, TimeOnly t) => ToUtc(d, t));

        _customers.Setup(r => r.GetByEmailAsync(Email)).ReturnsAsync(_customer);
        _offerings.Setup(r => r.GetByProfessionalAndServiceAsync(1, 1)).ReturnsAsync(_offering);
        _openingHours
            .Setup(s => s.GetOpeningHoursOfTheProfessionalByDay(1, DayOfWeek.Monday))
            .ReturnsAsync(new[] { TestEntities.OpeningHours(_professional, DayOfWeek.Monday, "09:00", "18:00") });
        _repository
            .Setup(r => r.GetSchedulingHoursOfTheProfessionalByDay(1, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>()))
            .ReturnsAsync(Array.Empty<SchedulingHours>());
        _repository
            .Setup(r => r.CreateAsync(It.IsAny<SchedulingHours>()))
            .ReturnsAsync((SchedulingHours s) => s);

        _sut = new SchedulingHoursService(
            _repository.Object,
            _openingHours.Object,
            _customers.Object,
            _offerings.Object,
            _dateTimeProvider.Object);
    }

    private static DateTimeOffset ToUtc(DateOnly date, TimeOnly time)
        => new DateTimeOffset(date.ToDateTime(time), BarbershopOffset).ToUniversalTime();

    private static SchedulingRequest Request(string start = "10:00", string email = Email) => new()
    {
        CustomerEmail = email,
        ProfessionalId = 1,
        ServiceId = 1,
        Date = Date,
        StartTime = TimeOnly.Parse(start)
    };

    [Fact]
    public async Task CreateAsync_WithFreeSlot_ShouldPersistAppointmentWithOfferingDuration()
    {
        var result = await _sut.CreateAsync(Request(email: "  " + Email + " "));

        Assert.True(result.IsSuccess);
        Assert.Equal(ToUtc(Date, new TimeOnly(10, 0)), result.Value.StartDate);
        Assert.Equal(ToUtc(Date, new TimeOnly(10, 30)), result.Value.EndDate);
        Assert.Equal(_customer.Name, result.Value.CustomerName);
        _repository.Verify(r => r.CreateAsync(It.Is<SchedulingHours>(s =>
            s.Customer == _customer && s.ProfessionalServiceOffering == _offering)), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenCustomerDoesNotExist_ShouldReturnNotFound()
    {
        var result = await _sut.CreateAsync(Request(email: "ninguem@email.com"));

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        _repository.Verify(r => r.CreateAsync(It.IsAny<SchedulingHours>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenProfessionalDoesNotOfferService_ShouldReturnNotFound()
    {
        _offerings.Setup(r => r.GetByProfessionalAndServiceAsync(1, 1)).ReturnsAsync((ProfessionalServiceOffering?)null);

        var result = await _sut.CreateAsync(Request());

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task CreateAsync_InThePast_ShouldReturnBusinessRule()
    {
        _dateTimeProvider.Setup(p => p.GetCurrentInstant()).Returns(ToUtc(Date, new TimeOnly(11, 0)));

        var result = await _sut.CreateAsync(Request("10:00"));

        Assert.Equal(ErrorType.BusinessRule, result.Error.Type);
    }

    [Theory]
    [InlineData("08:30")] // começa antes do expediente
    [InlineData("17:45")] // termina depois do expediente
    public async Task CreateAsync_OutsideOpeningHours_ShouldReturnBusinessRule(string start)
    {
        var result = await _sut.CreateAsync(Request(start));

        Assert.Equal(ErrorType.BusinessRule, result.Error.Type);
        _repository.Verify(r => r.CreateAsync(It.IsAny<SchedulingHours>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenSlotOverlapsExistingAppointment_ShouldReturnConflict()
    {
        var existing = TestEntities.Scheduling(
            TestEntities.Customer(2), _offering, ToUtc(Date, new TimeOnly(9, 45)), ToUtc(Date, new TimeOnly(10, 15)));
        _repository
            .Setup(r => r.GetSchedulingHoursOfTheProfessionalByDay(1, It.IsAny<DateTimeOffset>(), It.IsAny<DateTimeOffset>()))
            .ReturnsAsync(new[] { existing });

        var result = await _sut.CreateAsync(Request("10:00"));

        Assert.Equal(ErrorType.Conflict, result.Error.Type);
        _repository.Verify(r => r.CreateAsync(It.IsAny<SchedulingHours>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_ShouldCheckOverlapAgainstRequestedInterval()
    {
        await _sut.CreateAsync(Request("10:00"));

        _repository.Verify(r => r.GetSchedulingHoursOfTheProfessionalByDay(
            1, ToUtc(Date, new TimeOnly(10, 0)), ToUtc(Date, new TimeOnly(10, 30))), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenInsertHitsUniqueIndex_ShouldReturnConflict()
    {
        _repository
            .Setup(r => r.CreateAsync(It.IsAny<SchedulingHours>()))
            .ThrowsAsync(new UniqueConstraintViolationException("Duplicate key", null!));

        var result = await _sut.CreateAsync(Request());

        Assert.Equal(ErrorType.Conflict, result.Error.Type);
    }
}
