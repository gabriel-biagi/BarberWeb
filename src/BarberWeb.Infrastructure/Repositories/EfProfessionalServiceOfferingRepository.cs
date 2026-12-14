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
            .Where(p => p.ProfessionalId == professionalId && p.ServiceId == serviceId && p.DeletedAt == null)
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
            .FirstOrDefaultAsync(p => p.ProfessionalId == professionalId && p.ServiceId == serviceId && p.DeletedAt == null);
    }

    public async Task<List<ProfessionalServiceOffering>> GetByProfessionalAsync(int professionalId)
    {
        // O Include de Professional aplica o filtro de exclusão lógica: profissional desativado não retorna ofertas.
        return await _context.ProfessionalOfferings
            .AsNoTracking()
            .Include(p => p.Professional)
            .Include(p => p.Service)
            .Where(p => p.ProfessionalId == professionalId && p.DeletedAt == null)
            .OrderBy(p => p.Service.Name)
            .ToListAsync();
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

    public async Task UpdateAsync(ProfessionalServiceOffering offering)
    {
        ArgumentNullException.ThrowIfNull(offering);
        // A oferta vem de GetByProfessionalAndServiceAsync, já rastreada: o SaveChanges grava só o que mudou.
        // Não usar Update(), que marcaria também Professional e Service como modificados.
        await _context.SaveChangesAsync();
    }

    public async Task DeactivateAsync(ProfessionalServiceOffering offering, IReadOnlyCollection<SchedulingHours> canceledAppointments)
    {
        ArgumentNullException.ThrowIfNull(offering);
        ArgumentNullException.ThrowIfNull(canceledAppointments);
        // O esperado é que oferta e agendamentos já sejam rastreados pelo mesmo contexto. Se algum veio
        // sem rastreamento (AsNoTracking), ele é anexado aqui, marcando só as colunas alteradas; sem
        // isso o SaveChanges o ignoraria em silêncio. Um único SaveChanges grava tudo na mesma transação.
        if (_context.Entry(offering).State == EntityState.Detached)
        {
            _context.ProfessionalOfferings.Attach(offering);
            _context.Entry(offering).Property(o => o.DeletedAt).IsModified = true;
        }

        foreach (var appointment in canceledAppointments)
        {
            if (_context.Entry(appointment).State != EntityState.Detached)
                continue;

            _context.Appointments.Attach(appointment);
            var entry = _context.Entry(appointment);
            entry.Property(a => a.CanceledAt).IsModified = true;
            entry.Property(a => a.CancellationReason).IsModified = true;
        }

        await _context.SaveChangesAsync();
    }
}