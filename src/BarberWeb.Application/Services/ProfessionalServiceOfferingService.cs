using BarberWeb.Application.Common;
using BarberWeb.Application.Common.Interfaces;
using BarberWeb.Application.DTOs.Request;
using BarberWeb.Application.DTOs.Response;
using BarberWeb.Application.Services.Interfaces;
using BarberWeb.Domain.Entities;
using BarberWeb.Domain.Exception;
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
        throw new NotImplementedException();
    }

    public async Task<Result<ProfessionalServiceOfferingResponse>> CreateAsync(int professionalId, ProfessionalServiceOfferingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var professional = await _professionalRepository.GetByIdAsync(professionalId);
        if (professional == null)
            return Result<ProfessionalServiceOfferingResponse>.Failure(ErrorType.NotFound, "Professional not found.");

        var service = await _serviceRepository.GetByIdAsync(request.ServiceId);
        if (service == null)
            return Result<ProfessionalServiceOfferingResponse>.Failure(ErrorType.NotFound, "Service not found.");

        var offering = new ProfessionalServiceOffering(
            professional,
            service,
            request.Price,
            TimeSpan.FromMinutes(request.DurationMinutes));

        try
        {
            // A unicidade (profissional + serviço ativo) é garantida pelo índice do banco; sem pré-checagem,
            // não há janela entre verificar e inserir.
            var created = await _repository.CreateAsync(offering);
            return Result<ProfessionalServiceOfferingResponse>.Success(ToResponse(created));
        }
        catch (UniqueConstraintViolationException)
        {
            return Result<ProfessionalServiceOfferingResponse>.Failure(
                ErrorType.Conflict, "The professional already offers this service.");
        }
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

    private static ProfessionalServiceOfferingResponse ToResponse(ProfessionalServiceOffering offering)
    {
        ArgumentNullException.ThrowIfNull(offering);
        return new ProfessionalServiceOfferingResponse
        {
            ServiceId = offering.ServiceId,
            ServiceName = offering.Service.Name,
            Price = offering.Price,
            DurationMinutes = (int)offering.Time.TotalMinutes
        };
    }
}
