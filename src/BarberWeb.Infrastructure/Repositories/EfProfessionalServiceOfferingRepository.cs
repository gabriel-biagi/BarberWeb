using BarberWeb.Domain.Entities;
using BarberWeb.Domain.Interfaces;
using BarberWeb.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;

namespace BarberWeb.Infrastructure.Repositories;

public class EfProfessionalServiceOfferingRepository : IProfessionalServiceOfferingRepository
{
    private readonly AppDbContext _context;

    public EfProfessionalServiceOfferingRepository(AppDbContext context)
    {
        _context = context;
    }
    
    public async Task<TimeSpan?> GetTimeSpanByServiceIdAndProfessionalId(int serviceId, int professionalId)
    {
        TimeSpan? timeSpan = await _context.ProfessionalOfferings
            .Where(p => p.ProfessionalId == professionalId && p.ServiceId == serviceId)
            .Select(p => (TimeSpan?)p.Time)
            .FirstOrDefaultAsync();

        return timeSpan;
    }

    public async Task<ProfessionalServiceOffering?> GetByProfessionalAndServiceAsync(int professionalId, int serviceId)
    {
        // O Include de Professional aplica o filtro de exclusão lógica: profissional desativado não retorna oferta.
        return await _context.ProfessionalOfferings
            .Include(p => p.Professional)
            .Include(p => p.Service)
            .FirstOrDefaultAsync(p => p.ProfessionalId == professionalId && p.ServiceId == serviceId);
    }

    public Task<List<ProfessionalServiceOffering>> GetByProfessionalAsync(int professionalId)
    {
        // TODO: implementar.
        throw new NotImplementedException();
    }

    public Task<ProfessionalServiceOffering> CreateAsync(ProfessionalServiceOffering offering)
    {
        // TODO: implementar.
        throw new NotImplementedException();
    }

    public Task UpdateAsync(ProfessionalServiceOffering offering)
    {
        // TODO: implementar.
        throw new NotImplementedException();
    }

    public Task DeactivateAsync(ProfessionalServiceOffering offering, IReadOnlyCollection<SchedulingHours> canceledAppointments)
    {
        // TODO: implementar.
        throw new NotImplementedException();
    }
}