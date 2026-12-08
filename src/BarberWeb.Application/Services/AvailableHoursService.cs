
using BarberWeb.Application.Common;
using BarberWeb.Application.Common.Interfaces;
using BarberWeb.Application.DTOs;
using BarberWeb.Application.Services.Interfaces;

namespace BarberWeb.Application.Services;

public class AvailableHoursService : IAvailableHoursService
{
    private static readonly TimeSpan MaxServiceDuration = TimeSpan.FromHours(24);

    private readonly IOpeningHoursService _openingHoursService;
    private readonly ISchedulingHoursService _schedulingHoursService;
    private readonly IProfessionalServiceOfferingService _professionalServiceOfferingService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AvailableHoursService(
        IOpeningHoursService openingHoursService,
        ISchedulingHoursService schedulingHoursService,
        IProfessionalServiceOfferingService professionalServiceOfferingService,
        IDateTimeProvider dateTimeProvider)
    {
        _openingHoursService = openingHoursService;
        _schedulingHoursService = schedulingHoursService;
        _professionalServiceOfferingService = professionalServiceOfferingService;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Result<IEnumerable<AvailableSlotDto>>> GetAvailableSlotsByProfessionalAndDateAsync(
        int professionalId,
        DateOnly localDate,
        int serviceId)
    {
        DayOfWeek dayOfWeek = localDate.DayOfWeek;


        var (utcStart, utcEnd) = _dateTimeProvider.GetUtcRangeForLocalDay(localDate);

        var openingHours = await _openingHoursService
            .GetOpeningHoursOfTheProfessionalByDay(professionalId, dayOfWeek);


        var schedulingHours = await _schedulingHoursService
            .GetSchedulingHoursOfTheProfessionalByDay(professionalId, utcStart, utcEnd);

        TimeSpan? professionalServiceOffering =
            await _professionalServiceOfferingService
                .GetTimeSpanByServiceIdAndProfessionalId(serviceId, professionalId);

        if (professionalServiceOffering is null)
        {
            return Result<IEnumerable<AvailableSlotDto>>.Failure(
                ErrorType.BusinessRule,
                "The professional does not have a defined duration for the specific Service");
        }

        TimeSpan duration = professionalServiceOffering.Value;
        
        if (duration <= TimeSpan.Zero || duration >= MaxServiceDuration)
        {
            return Result<IEnumerable<AvailableSlotDto>>.Failure(
                ErrorType.BusinessRule,
                "The service duration must be greater than zero and less than 24 hours.");
        }

        List<AvailableSlotDto> availableSlotsDto = new();

        foreach (var bloco in openingHours)
        {
            TimeSpan blockEnd = bloco.EndTime.ToTimeSpan();
            TimeSpan slotStart = bloco.StartTime.ToTimeSpan();
            string professionalName = bloco.Professional.Name;

            while (slotStart + duration <= blockEnd)
            {
                TimeOnly currentStart = TimeOnly.FromTimeSpan(slotStart);
                TimeOnly currentEnd = TimeOnly.FromTimeSpan(slotStart + duration);
                
                DateTimeOffset candidateStartUtc =
                    _dateTimeProvider.ConvertLocalToUtc(localDate, currentStart);

                DateTimeOffset candidateEndUtc =
                    _dateTimeProvider.ConvertLocalToUtc(localDate, currentEnd);
                
                bool isOccupied = schedulingHours.Any(s =>
                    s.StartDate < candidateEndUtc &&
                    s.EndDate > candidateStartUtc);

                if (!isOccupied)
                {
                    availableSlotsDto.Add(
                        new AvailableSlotDto(
                            currentStart,
                            currentEnd,
                            professionalName));
                }

                slotStart += duration;
            }
        }

        return Result<IEnumerable<AvailableSlotDto>>.Success(availableSlotsDto);
    }
}
