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
    // A busca da oferta já descarta profissional inexistente ou desativado, então a falha não distingue os casos.
    private const string OfferingOrProfessionalNotFound =
        "Service offering not found: the professional does not exist (or was deactivated) or does not offer this service.";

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

    public async Task<Result<List<ProfessionalServiceOfferingResponse>>> GetByProfessionalAsync(int professionalId)
    {
        if (!await _professionalRepository.ExistsAsync(professionalId))
            return Result<List<ProfessionalServiceOfferingResponse>>.Failure(ErrorType.NotFound, "Professional not found.");

        var offerings = await _repository.GetByProfessionalAsync(professionalId);
        return Result<List<ProfessionalServiceOfferingResponse>>.Success(offerings.Select(ToResponse).ToList());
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
            var created = await _repository.CreateAsync(offering);
            return Result<ProfessionalServiceOfferingResponse>.Success(ToResponse(created));
        }
        catch (UniqueConstraintViolationException)
        {
            return Result<ProfessionalServiceOfferingResponse>.Failure(
                ErrorType.Conflict, "The professional already offers this service.");
        }
    }

    public async Task<Result<ProfessionalServiceOfferingResponse>> UpdateAsync(int professionalId, int serviceId, ProfessionalServiceOfferingUpdateRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        var offering = await _repository.GetByProfessionalAndServiceAsync(professionalId, serviceId);
        if (offering == null)
            return Result<ProfessionalServiceOfferingResponse>.Failure(ErrorType.NotFound, OfferingOrProfessionalNotFound);

        // Agendamentos já feitos guardam o próprio início e fim: mudar a duração não os altera.
        offering.Update(request.Price, TimeSpan.FromMinutes(request.DurationMinutes));

        await _repository.UpdateAsync(offering);
        return Result<ProfessionalServiceOfferingResponse>.Success(ToResponse(offering));
    }

    public async Task<Result> DeleteAsync(int professionalId, int serviceId, bool confirmCancellation = false)
    {
        var offering = await _repository.GetByProfessionalAndServiceAsync(professionalId, serviceId);
        if (offering == null)
            return Result.Failure(ErrorType.NotFound, OfferingOrProfessionalNotFound);

        var now = _dateTimeProvider.GetCurrentInstant();
        var futureAppointments = await _schedulingHoursRepository.GetFutureActiveByOfferingAsync(offering.Id, now);

        if (futureAppointments.Count > 0 && !confirmCancellation)
        {
            return Result.Failure(
                ErrorType.BusinessRule,
                $"Service offering has {futureAppointments.Count} future appointment(s) that will be canceled " +
                "if the offering is removed. Repeat the request with confirm=true to proceed.");
        }

        foreach (var appointment in futureAppointments)
            appointment.Cancel(now, CancellationReason.ServiceOfferingRemoved);

        offering.Deactivate(now);

        await _repository.DeactivateAsync(offering, futureAppointments);
        return Result.Success();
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
