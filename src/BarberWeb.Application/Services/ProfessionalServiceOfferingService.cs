using BarberWeb.Application.Common;
using BarberWeb.Application.Common.Interfaces;
using BarberWeb.Application.DTOs.Request;
using BarberWeb.Application.DTOs.Response;
using BarberWeb.Application.Services.Interfaces;
using BarberWeb.Domain.Interfaces;

namespace BarberWeb.Application.Services;

public class ProfessionalServiceOfferingService : IProfessionalServiceOfferingService
{
    private readonly IProfessionalServiceOfferingRepository _repository;
    private readonly IProfessionalRepository _professionalRepository;
    private readonly IServiceRepository _serviceRepository;
    private readonly ISchedulingHoursRepository _schedulingHoursRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public ProfessionalServiceOfferingService(
        IProfessionalServiceOfferingRepository repository,
        IProfessionalRepository professionalRepository,
        IServiceRepository serviceRepository,
        ISchedulingHoursRepository schedulingHoursRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _repository = repository;
        _professionalRepository = professionalRepository;
        _serviceRepository = serviceRepository;
        _schedulingHoursRepository = schedulingHoursRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<TimeSpan?> GetTimeSpanByServiceIdAndProfessionalId(int serviceId, int professionalId)
    {
        TimeSpan? timeSpan = await _repository.GetTimeSpanByServiceIdAndProfessionalId(serviceId, professionalId);
        return timeSpan;
    }

    public Task<Result<List<ProfessionalServiceOfferingResponse>>> GetByProfessionalAsync(int professionalId)
    {
        // TODO: implementar.
        throw new NotImplementedException();
    }

    public Task<Result<ProfessionalServiceOfferingResponse>> CreateAsync(int professionalId, ProfessionalServiceOfferingRequest request)
    {
        // TODO: implementar.
        throw new NotImplementedException();
    }

    public Task<Result<ProfessionalServiceOfferingResponse>> UpdateAsync(int professionalId, int serviceId, ProfessionalServiceOfferingUpdateRequest request)
    {
        // TODO: implementar.
        throw new NotImplementedException();
    }

    public Task<Result> DeleteAsync(int professionalId, int serviceId, bool confirmCancellation = false)
    {
        // TODO: implementar.
        throw new NotImplementedException();
    }
}
