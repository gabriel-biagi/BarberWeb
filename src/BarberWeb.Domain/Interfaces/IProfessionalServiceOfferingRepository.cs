using BarberWeb.Domain.Entities;

namespace BarberWeb.Domain.Interfaces;

/// <remarks>
/// Ofertas usam exclusão lógica (<see cref="ProfessionalServiceOffering.DeletedAt"/>) sem filtro global:
/// agendamentos antigos continuam apontando para a oferta. Por isso cada consulta abaixo
/// precisa descartar as ofertas desativadas explicitamente.
/// </remarks>
public interface IProfessionalServiceOfferingRepository
{
    /// <summary>Duração da oferta ativa, ou nulo se não houver.</summary>
    Task<TimeSpan?> GetTimeSpanByServiceIdAndProfessionalId(int serviceId, int professionalId);

    /// <summary>
    /// Oferta ativa do serviço pelo profissional, com <c>Professional</c> e <c>Service</c> carregados e rastreados
    /// (a oferta entra no grafo de um novo agendamento ou é alterada e persistida). Retorna nulo se o profissional estiver desativado.
    /// </summary>
    Task<ProfessionalServiceOffering?> GetByProfessionalAndServiceAsync(int professionalId, int serviceId);

    /// <summary>Ofertas ativas do profissional, com <c>Service</c> carregado, sem rastreamento.</summary>
    Task<List<ProfessionalServiceOffering>> GetByProfessionalAsync(int professionalId);

    /// <summary>Persiste uma nova oferta. Profissional e serviço já existem no banco e não devem ser reinseridos.</summary>
    /// <exception cref="Exception.UniqueConstraintViolationException">O profissional já tem oferta ativa para o serviço.</exception>
    Task<ProfessionalServiceOffering> CreateAsync(ProfessionalServiceOffering offering);

    /// <summary>Persiste as alterações de uma oferta carregada por <see cref="GetByProfessionalAndServiceAsync"/>.</summary>
    Task UpdateAsync(ProfessionalServiceOffering offering);

    /// <summary>
    /// Persiste, em uma única transação, a desativação da oferta e o cancelamento dos agendamentos
    /// (ambos já aplicados nas entidades). O esperado é que estejam rastreados pelo mesmo contexto; os que
    /// vierem sem rastreamento são anexados, marcando só as colunas alteradas.
    /// </summary>
    Task DeactivateAsync(ProfessionalServiceOffering offering, IReadOnlyCollection<SchedulingHours> canceledAppointments);
}
