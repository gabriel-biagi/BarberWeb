using BarberWeb.Application.Common;
using BarberWeb.Application.DTOs.Request;
using BarberWeb.Application.DTOs.Response;

namespace BarberWeb.Application.Services.Interfaces;

public interface IProfessionalServiceOfferingService
{
    Task<TimeSpan?> GetTimeSpanByServiceIdAndProfessionalId(int serviceId, int professionalId);

    /// <summary>Ofertas ativas do profissional. NotFound se o profissional não existir.</summary>
    Task<Result<List<ProfessionalServiceOfferingResponse>>> GetByProfessionalAsync(int professionalId);

    /// <summary>
    /// Liga o serviço ao profissional. NotFound se o profissional ou o serviço não existirem;
    /// Conflict se o profissional já oferecer esse serviço (oferta ativa).
    /// </summary>
    Task<Result<ProfessionalServiceOfferingResponse>> CreateAsync(int professionalId, ProfessionalServiceOfferingRequest request);

    /// <summary>Substitui preço e duração da oferta ativa. NotFound se a oferta não existir.</summary>
    Task<Result<ProfessionalServiceOfferingResponse>> UpdateAsync(int professionalId, int serviceId, ProfessionalServiceOfferingUpdateRequest request);

    /// <summary>
    /// Exclusão lógica da oferta. NotFound se a oferta não existir. Com agendamentos futuros,
    /// falha (BusinessRule) a menos que <paramref name="confirmCancellation"/> seja verdadeiro;
    /// nesse caso, cancela-os com <c>CancellationReason.ServiceOfferingRemoved</c>.
    /// </summary>
    Task<Result> DeleteAsync(int professionalId, int serviceId, bool confirmCancellation = false);
}
