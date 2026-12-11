using BarberWeb.Domain.Entities;
using BarberWeb.Domain.Exception;
using BarberWeb.Domain.Interfaces;
using BarberWeb.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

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

    public async Task<ProfessionalServiceOffering> CreateAsync(ProfessionalServiceOffering offering)
    {
        ArgumentNullException.ThrowIfNull(offering);
        try
        {
            // Attach, e não Add: o profissional costuma chegar sem rastreamento (AsNoTracking) e o Add
            // tentaria inseri-lo de novo. No Attach, entidades com chave preenchida (profissional e
            // serviço) ficam como já existentes e só a oferta, sem Id, é inserida.
            _context.ProfessionalOfferings.Attach(offering);
            await _context.SaveChangesAsync();
            return offering;
        }
        catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 })
        {
            _context.Entry(offering).State = EntityState.Detached;
            throw new UniqueConstraintViolationException("The professional already offers this service.", ex);
        }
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