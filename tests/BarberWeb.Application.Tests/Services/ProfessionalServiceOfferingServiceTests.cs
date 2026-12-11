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
}
