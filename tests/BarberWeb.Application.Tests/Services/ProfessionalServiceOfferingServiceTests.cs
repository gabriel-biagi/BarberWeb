using BarberWeb.Application.Common;
using BarberWeb.Application.Common.Interfaces;
using BarberWeb.Application.DTOs.Request;
using BarberWeb.Application.Services;
using BarberWeb.Application.Tests.Builders;
using BarberWeb.Domain.Entities;
using BarberWeb.Domain.Exception;
using BarberWeb.Domain.Interfaces;
using Moq;

namespace BarberWeb.Application.Tests.Services;

public class ProfessionalServiceOfferingServiceTests
{
    private readonly Mock<IProfessionalServiceOfferingRepository> _repository = new();
    private readonly Mock<IProfessionalRepository> _professionals = new();
    private readonly Mock<IServiceRepository> _services = new();
    private readonly Mock<ISchedulingHoursRepository> _scheduling = new();
    private readonly Mock<IDateTimeProvider> _dateTimeProvider = new();

    private readonly Professional _professional = TestEntities.Professional(8);
    private readonly Service _catalogService = TestEntities.Service(7, "Corte");
    private readonly ProfessionalServiceOfferingService _sut;

    public ProfessionalServiceOfferingServiceTests()
    {
        _professionals.Setup(r => r.GetByIdAsync(8)).ReturnsAsync(_professional);
        _professionals.Setup(r => r.ExistsAsync(8)).ReturnsAsync(true);
        _services.Setup(r => r.GetByIdAsync(7)).ReturnsAsync(_catalogService);
        _repository
            .Setup(r => r.CreateAsync(It.IsAny<ProfessionalServiceOffering>()))
            .ReturnsAsync((ProfessionalServiceOffering o) => o);

        _sut = new ProfessionalServiceOfferingService(
            _repository.Object,
            _professionals.Object,
            _services.Object,
            _scheduling.Object,
            _dateTimeProvider.Object);
    }

    private static ProfessionalServiceOfferingRequest Request(int serviceId = 7) => new()
    {
        ServiceId = serviceId,
        Price = 45.50m,
        DurationMinutes = 30
    };

    [Fact]
    public async Task CreateAsync_WithValidRequest_ShouldPersistOfferingAndReturnResponse()
    {
        var result = await _sut.CreateAsync(8, Request());

        Assert.True(result.IsSuccess);
        Assert.Equal(7, result.Value.ServiceId);
        Assert.Equal("Corte", result.Value.ServiceName);
        Assert.Equal(45.50m, result.Value.Price);
        Assert.Equal(30, result.Value.DurationMinutes);
        _repository.Verify(r => r.CreateAsync(It.Is<ProfessionalServiceOffering>(o =>
            o.Professional == _professional
            && o.Service == _catalogService
            && o.Price == 45.50m
            && o.Time == TimeSpan.FromMinutes(30))), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenProfessionalDoesNotExist_ShouldReturnNotFound()
    {
        var result = await _sut.CreateAsync(99, Request());

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        _repository.Verify(r => r.CreateAsync(It.IsAny<ProfessionalServiceOffering>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenServiceDoesNotExist_ShouldReturnNotFound()
    {
        var result = await _sut.CreateAsync(8, Request(serviceId: 99));

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        _repository.Verify(r => r.CreateAsync(It.IsAny<ProfessionalServiceOffering>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenProfessionalAlreadyOffersService_ShouldReturnConflict()
    {
        _repository
            .Setup(r => r.CreateAsync(It.IsAny<ProfessionalServiceOffering>()))
            .ThrowsAsync(new UniqueConstraintViolationException("Duplicate key", null!));

        var result = await _sut.CreateAsync(8, Request());

        Assert.Equal(ErrorType.Conflict, result.Error.Type);
    }

    private ProfessionalServiceOffering Offering()
        => TestEntities.Offering(_professional, _catalogService, TimeSpan.FromMinutes(30));

    // ---------- GetByProfessionalAsync ----------

    [Fact]
    public async Task GetByProfessionalAsync_WhenProfessionalDoesNotExist_ShouldReturnNotFound()
    {
        var result = await _sut.GetByProfessionalAsync(99);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        _repository.Verify(r => r.GetByProfessionalAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task GetByProfessionalAsync_WithoutOfferings_ShouldReturnEmptyList()
    {
        _repository.Setup(r => r.GetByProfessionalAsync(8)).ReturnsAsync(new List<ProfessionalServiceOffering>());

        var result = await _sut.GetByProfessionalAsync(8);

        Assert.True(result.IsSuccess);
        Assert.Empty(result.Value);
    }

    [Fact]
    public async Task GetByProfessionalAsync_ShouldMapOfferings()
    {
        _repository.Setup(r => r.GetByProfessionalAsync(8))
            .ReturnsAsync(new List<ProfessionalServiceOffering> { Offering() });

        var result = await _sut.GetByProfessionalAsync(8);

        var item = Assert.Single(result.Value);
        Assert.Equal(7, item.ServiceId);
        Assert.Equal("Corte", item.ServiceName);
        Assert.Equal(50m, item.Price);
        Assert.Equal(30, item.DurationMinutes);
    }

    // ---------- UpdateAsync ----------

    private static ProfessionalServiceOfferingUpdateRequest UpdateRequest() => new() { Price = 80m, DurationMinutes = 45 };

    [Fact]
    public async Task UpdateAsync_WhenOfferingDoesNotExist_ShouldReturnNotFound()
    {
        var result = await _sut.UpdateAsync(8, 7, UpdateRequest());

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        _repository.Verify(r => r.UpdateAsync(It.IsAny<ProfessionalServiceOffering>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_WithValidRequest_ShouldReplaceValuesAndPersist()
    {
        var offering = Offering();
        _repository.Setup(r => r.GetByProfessionalAndServiceAsync(8, 7)).ReturnsAsync(offering);

        var result = await _sut.UpdateAsync(8, 7, UpdateRequest());

        Assert.True(result.IsSuccess);
        Assert.Equal(80m, result.Value.Price);
        Assert.Equal(45, result.Value.DurationMinutes);
        _repository.Verify(r => r.UpdateAsync(offering), Times.Once);
    }

    // ---------- DeleteAsync ----------

    private static readonly DateTimeOffset Now = new(2026, 12, 14, 12, 0, 0, TimeSpan.Zero);

    private (ProfessionalServiceOffering Offering, SchedulingHours Appointment) SetupOfferingWithFutureAppointment()
    {
        var offering = Offering();
        var appointment = TestEntities.Scheduling(
            TestEntities.Customer(), offering, Now.AddDays(1), Now.AddDays(1).AddMinutes(30));
        _repository.Setup(r => r.GetByProfessionalAndServiceAsync(8, 7)).ReturnsAsync(offering);
        _dateTimeProvider.Setup(d => d.GetCurrentInstant()).Returns(Now);
        _scheduling.Setup(s => s.GetFutureActiveByOfferingAsync(It.IsAny<int>(), Now))
            .ReturnsAsync(new List<SchedulingHours> { appointment });
        return (offering, appointment);
    }

    [Fact]
    public async Task DeleteAsync_WhenOfferingDoesNotExist_ShouldReturnNotFound()
    {
        var result = await _sut.DeleteAsync(8, 7);

        Assert.Equal(ErrorType.NotFound, result.Error.Type);
        _repository.Verify(r => r.DeactivateAsync(It.IsAny<ProfessionalServiceOffering>(), It.IsAny<IReadOnlyCollection<SchedulingHours>>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_WithoutFutureAppointments_ShouldDeactivate()
    {
        var offering = Offering();
        _repository.Setup(r => r.GetByProfessionalAndServiceAsync(8, 7)).ReturnsAsync(offering);
        _dateTimeProvider.Setup(d => d.GetCurrentInstant()).Returns(Now);
        _scheduling.Setup(s => s.GetFutureActiveByOfferingAsync(It.IsAny<int>(), Now))
            .ReturnsAsync(new List<SchedulingHours>());

        var result = await _sut.DeleteAsync(8, 7);

        Assert.True(result.IsSuccess);
        Assert.Equal(Now, offering.DeletedAt);
        _repository.Verify(r => r.DeactivateAsync(offering, It.Is<IReadOnlyCollection<SchedulingHours>>(c => c.Count == 0)), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WithFutureAppointmentsAndNoConfirmation_ShouldReturnBusinessRuleAndChangeNothing()
    {
        var (offering, appointment) = SetupOfferingWithFutureAppointment();

        var result = await _sut.DeleteAsync(8, 7);

        Assert.Equal(ErrorType.BusinessRule, result.Error.Type);
        Assert.Contains("1 future appointment", result.Error.Message);
        Assert.False(offering.IsDeleted);
        Assert.False(appointment.IsCanceled);
        _repository.Verify(r => r.DeactivateAsync(It.IsAny<ProfessionalServiceOffering>(), It.IsAny<IReadOnlyCollection<SchedulingHours>>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_WithFutureAppointmentsAndConfirmation_ShouldCancelThemAndDeactivate()
    {
        var (offering, appointment) = SetupOfferingWithFutureAppointment();

        var result = await _sut.DeleteAsync(8, 7, confirmCancellation: true);

        Assert.True(result.IsSuccess);
        Assert.True(offering.IsDeleted);
        Assert.True(appointment.IsCanceled);
        Assert.Equal(CancellationReason.ServiceOfferingRemoved, appointment.CancellationReason);
        _repository.Verify(r => r.DeactivateAsync(offering, It.Is<IReadOnlyCollection<SchedulingHours>>(c => c.Contains(appointment))), Times.Once);
    }
}
