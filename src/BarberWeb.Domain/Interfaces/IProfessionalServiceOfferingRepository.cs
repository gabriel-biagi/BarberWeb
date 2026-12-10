using BarberWeb.Domain.Entities;

namespace BarberWeb.Domain.Interfaces;

public interface IProfessionalServiceOfferingRepository
{
    Task<TimeSpan?> GetTimeSpanByServiceIdAndProfessionalId(int serviceId, int professionalId);

    /// <summary>
    /// Oferta do serviço pelo profissional, com <c>Professional</c> e <c>Service</c> carregados e rastreados
    /// (a oferta entra no grafo de um novo agendamento). Retorna nulo se o profissional estiver desativado.
    /// </summary>
    Task<ProfessionalServiceOffering?> GetByProfessionalAndServiceAsync(int professionalId, int serviceId);
}