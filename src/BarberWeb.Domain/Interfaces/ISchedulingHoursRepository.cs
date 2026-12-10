using BarberWeb.Domain.Entities;

namespace BarberWeb.Domain.Interfaces
{
    public interface ISchedulingHoursRepository
    {
        /// <summary>Agendamentos não cancelados do profissional que se sobrepõem ao intervalo UTC informado.</summary>
        Task<IEnumerable<SchedulingHours>> GetSchedulingHoursOfTheProfessionalByDay(int professionalId, DateTimeOffset utcStart, DateTimeOffset utcEnd);

        /// <summary>
        /// Agendamentos não cancelados do profissional com <c>StartDate</c> posterior a <paramref name="now"/>.
        /// As entidades retornadas são rastreadas pelo contexto, para que o cancelamento possa ser persistido.
        /// </summary>
        Task<IReadOnlyList<SchedulingHours>> GetFutureActiveByProfessionalAsync(int professionalId, DateTimeOffset now);

        /// <summary>
        /// Agendamentos não cancelados do cliente com <c>StartDate</c> posterior a <paramref name="now"/>.
        /// As entidades retornadas são rastreadas pelo contexto, para que o cancelamento possa ser persistido.
        /// </summary>
        Task<IReadOnlyList<SchedulingHours>> GetFutureActiveByCustomerAsync(int customerId, DateTimeOffset now);

        /// <summary>
        /// Agendamentos não cancelados da oferta com <c>StartDate</c> posterior a <paramref name="now"/>.
        /// As entidades retornadas são rastreadas pelo contexto, para que o cancelamento possa ser persistido.
        /// </summary>
        Task<IReadOnlyList<SchedulingHours>> GetFutureActiveByOfferingAsync(int offeringId, DateTimeOffset now);

        /// <summary>Persiste um novo agendamento. Cliente e oferta devem estar rastreados pelo mesmo contexto.</summary>
        /// <exception cref="Exception.UniqueConstraintViolationException">
        /// Já existe agendamento ativo do profissional com o mesmo início e fim.
        /// </exception>
        Task<SchedulingHours> CreateAsync(SchedulingHours schedulingHours);
    }
}
