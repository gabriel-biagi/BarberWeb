using BarberWeb.Domain.Entities;

namespace BarberWeb.Domain.Interfaces
{
    public interface ISchedulingHoursRepository
    {
        Task<IEnumerable<SchedulingHours>> GetSchedulingHoursOfTheProfessionalByDay(int professionalId, DateTimeOffset utcStart, DateTimeOffset utcEnd);
        Task<IReadOnlyList<SchedulingHours>> GetFutureActiveByProfessionalAsync(int professionalId, DateTimeOffset now);
        Task<IReadOnlyList<SchedulingHours>> GetFutureActiveByCustomerAsync(int customerId, DateTimeOffset now);
        Task<IReadOnlyList<SchedulingHours>> GetFutureActiveByOfferingAsync(int offeringId, DateTimeOffset now);
        Task<SchedulingHours> CreateAsync(SchedulingHours schedulingHours);
        
        /// <summary>
        /// Grava o agendamento somente se o profissional estiver livre no período.
        /// Retorna null se houver sobreposição com outro agendamento ativo.
        /// </summary>
        Task<SchedulingHours?> CreateIfFreeAsync(SchedulingHours appointment);
    }
}
