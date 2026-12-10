using BarberWeb.Application.Common;
using BarberWeb.Application.DTOs.Request;
using BarberWeb.Application.DTOs.Response;
using BarberWeb.Domain.Entities;

namespace BarberWeb.Application.Services.Interfaces;

public interface ISchedulingHoursService
{
    Task<IEnumerable<SchedulingHours>> GetSchedulingHoursOfTheProfessionalByDay(int professionalId, DateTimeOffset utcStart, DateTimeOffset utcEnd);

    /// <summary>
    /// Cria um agendamento para o cliente identificado pelo email. Falha se o cliente ou a oferta
    /// não existirem, se o horário já passou, se não couber no expediente do profissional
    /// ou se sobrepuser outro agendamento ativo.
    /// </summary>
    Task<Result<SchedulingResponse>> CreateAsync(SchedulingRequest request);
}
