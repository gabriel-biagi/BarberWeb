using BarberWeb.Application.Common;
using BarberWeb.Application.Common.Interfaces;
using BarberWeb.Application.DTOs.Request;
using BarberWeb.Application.DTOs.Response;
using BarberWeb.Application.Services.Interfaces;
using BarberWeb.Domain.Entities;
using BarberWeb.Domain.Exception;
using BarberWeb.Domain.Interfaces;

namespace BarberWeb.Application.Services;

public class SchedulingHoursService : ISchedulingHoursService
{
    private const string SlotTakenMessage = "The professional already has an appointment that overlaps this time.";

    private readonly ISchedulingHoursRepository _repository;
    private readonly IOpeningHoursService _openingHoursService;
    private readonly ICustomerRepository _customerRepository;
    private readonly IProfessionalServiceOfferingRepository _offeringRepository;
    private readonly IDateTimeProvider _dateTimeProvider;

    public SchedulingHoursService(
        ISchedulingHoursRepository repository,
        IOpeningHoursService openingHoursService,
        ICustomerRepository customerRepository,
        IProfessionalServiceOfferingRepository offeringRepository,
        IDateTimeProvider dateTimeProvider)
    {
        _repository = repository;
        _openingHoursService = openingHoursService;
        _customerRepository = customerRepository;
        _offeringRepository = offeringRepository;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<IEnumerable<SchedulingHours>> GetSchedulingHoursOfTheProfessionalByDay(int professionalId, DateTimeOffset utcStart, DateTimeOffset utcEnd)
    {
        var schedulingHours = await _repository.GetSchedulingHoursOfTheProfessionalByDay(professionalId, utcStart, utcEnd);
        return schedulingHours;
    }

    public async Task<Result<SchedulingResponse>> CreateAsync(SchedulingRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Date is not { } localDate || request.StartTime is not { } localStart)
            return Result<SchedulingResponse>.Failure(ErrorType.InvalidEntry, "Date and start time are required.");

        // Ponto único de identificação do cliente: quando houver token, só esta linha muda.
        var customer = await _customerRepository.GetByEmailAsync(request.CustomerEmail.Trim());
        if (customer == null)
            return Result<SchedulingResponse>.Failure(ErrorType.NotFound, "Customer not found.");

        var offering = await _offeringRepository.GetByProfessionalAndServiceAsync(request.ProfessionalId, request.ServiceId);
        if (offering == null)
            return Result<SchedulingResponse>.Failure(ErrorType.NotFound, "The professional does not offer this service.");

        var duration = offering.Time;
        var utcStart = _dateTimeProvider.ConvertLocalToUtc(localDate, localStart);
        var utcEnd = utcStart + duration;

        if (utcStart <= _dateTimeProvider.GetCurrentInstant())
            return Result<SchedulingResponse>.Failure(ErrorType.BusinessRule, "Appointments must start in the future.");

        var openingHours = await _openingHoursService
            .GetOpeningHoursOfTheProfessionalByDay(request.ProfessionalId, localDate.DayOfWeek);
        if (!openingHours.Any(block => block.Fits(localStart, duration)))
            return Result<SchedulingResponse>.Failure(ErrorType.BusinessRule, "The appointment is outside the professional's opening hours.");

        var overlapping = await _repository.GetSchedulingHoursOfTheProfessionalByDay(request.ProfessionalId, utcStart, utcEnd);
        if (overlapping.Any())
            return Result<SchedulingResponse>.Failure(ErrorType.Conflict, SlotTakenMessage);

        try
        {
            var created = await _repository.CreateAsync(new SchedulingHours(customer, offering, utcStart, utcEnd));
            return Result<SchedulingResponse>.Success(ToResponse(created));
        }
        catch (UniqueConstraintViolationException)
        {
            // Outro pedido gravou o mesmo horário entre a verificação acima e o insert.
            return Result<SchedulingResponse>.Failure(ErrorType.Conflict, SlotTakenMessage);
        }
    }

    private static SchedulingResponse ToResponse(SchedulingHours schedulingHours) => new()
    {
        Id = schedulingHours.Id,
        CustomerName = schedulingHours.Customer.Name,
        ProfessionalName = schedulingHours.ProfessionalServiceOffering.Professional.Name,
        ServiceName = schedulingHours.ProfessionalServiceOffering.Service.Name,
        Price = schedulingHours.ProfessionalServiceOffering.Price,
        StartDate = schedulingHours.StartDate,
        EndDate = schedulingHours.EndDate
    };
}
