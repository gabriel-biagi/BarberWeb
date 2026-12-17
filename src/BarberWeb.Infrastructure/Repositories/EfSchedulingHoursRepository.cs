using BarberWeb.Domain.Interfaces;
using BarberWeb.Domain.Entities;
using BarberWeb.Infrastructure.Context;
using BarberWeb.Domain.Exception;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace BarberWeb.Infrastructure.Repositories
{
    public class EfSchedulingHoursRepository : ISchedulingHoursRepository
    {
        private readonly AppDbContext _context;

        public EfSchedulingHoursRepository(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IEnumerable<SchedulingHours>> GetSchedulingHoursOfTheProfessionalByDay(int professionalId, DateTimeOffset utcStart, DateTimeOffset utcEnd)
        {
            var schedulingHours = await _context.Appointments.Include(s => s.ProfessionalServiceOffering)
                .Where(s => s.ProfessionalId == professionalId)
                .Where(s => s.CanceledAt == null)
                .Where(s => s.StartDate < utcEnd && s.EndDate > utcStart)
                .ToListAsync();

            return schedulingHours;
        }

        public async Task<IReadOnlyList<SchedulingHours>> GetFutureActiveByProfessionalAsync(int professionalId, DateTimeOffset now)
        {
            return await _context.Appointments
                .Where(s => s.ProfessionalId == professionalId)
                .Where(s => s.CanceledAt == null)
                .Where(s => s.StartDate > now)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<SchedulingHours>> GetFutureActiveByCustomerAsync(int customerId, DateTimeOffset now)
        {
            return await _context.Appointments
                .Where(s => s.CustomerId == customerId)
                .Where(s => s.CanceledAt == null)
                .Where(s => s.StartDate > now)
                .ToListAsync();
        }

        public async Task<IReadOnlyList<SchedulingHours>> GetFutureActiveByOfferingAsync(int offeringId, DateTimeOffset now)
        {
            return await _context.Appointments
                .Where(s => s.ProfessionalServiceOfferingId == offeringId)
                .Where(s => s.CanceledAt == null)
                .Where(s => s.StartDate > now)
                .ToListAsync();
        }

        public async Task<SchedulingHours> CreateAsync(SchedulingHours schedulingHours)
        {
            ArgumentNullException.ThrowIfNull(schedulingHours);
            try
            {
                _context.Appointments.Add(schedulingHours);
                await _context.SaveChangesAsync();
                return schedulingHours;
            }
            catch (DbUpdateException ex) when (ex.InnerException is MySqlException { Number: 1062 })
            {
                _context.Entry(schedulingHours).State = EntityState.Detached;
                throw new UniqueConstraintViolationException("The professional already has an appointment at this time.", ex);
            }
        }

        public async Task<SchedulingHours?> CreateIfFreeAsync(SchedulingHours appointment)
        {
            ArgumentNullException.ThrowIfNull(appointment);
            
            await using var transaction = await _context.Database.BeginTransactionAsync();

            await _context.Database.ExecuteSqlAsync(
                $"SELECT Id FROM Professionals WHERE Id = {appointment.ProfessionalId} FOR UPDATE"
            );

            var hasOverlap = await _context.Appointments.AnyAsync(a =>
                a.ProfessionalId == appointment.ProfessionalId &&
                a.CanceledAt == null &&
                a.StartDate < appointment.EndDate &&
                a.EndDate > appointment.StartDate);

            if (hasOverlap)
                return null;

            _context.Appointments.Add(appointment);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            
            return appointment;
        }
    }
}