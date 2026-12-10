using BarberWeb.Domain.Entities;
using BarberWeb.Domain.Exception;
using BarberWeb.Domain.Interfaces;
using BarberWeb.Infrastructure.Context;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace BarberWeb.Infrastructure.Repositories;

public class EfCustomerRepository(AppDbContext context) : ICustomerRepository
{
    public async Task<Customer?> GetByIdAsync(int id)
    {
        // Com rastreamento: UpdateAsync e DeactivateAsync dependem disso para detectar as alterações.
        return await context.Customers.FirstOrDefaultAsync(customer => customer.Id == id);
    }

    public async Task<Customer?> GetByEmailAsync(string email)
    {
        // Com rastreamento: o cliente pode entrar no grafo de um novo agendamento.
        return await context.Customers.FirstOrDefaultAsync(customer => customer.Email == email);
    }

    public async Task<List<Customer>> GetAllAsync()
    {
        return await context.Customers.AsNoTracking().OrderBy(customer => customer.Name).ToListAsync();
    }

    public async Task<Customer> CreateAsync(Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);
        try
        {
            context.Customers.Add(customer);
            await context.SaveChangesAsync();
            return customer;
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            context.Entry(customer).State = EntityState.Detached;
            throw new UniqueConstraintViolationException("A customer with the same email or phone number already exists.", ex);
        }
    }

    public async Task UpdateAsync(Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);
        try
        {
            await context.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (IsUniqueViolation(ex))
        {
            // Descarta a alteração rejeitada para não contaminar outro SaveChanges do mesmo contexto.
            await context.Entry(customer).ReloadAsync();
            throw new UniqueConstraintViolationException("A customer with the same email or phone number already exists.", ex);
        }
    }

    public async Task DeactivateAsync(Customer customer, IReadOnlyCollection<SchedulingHours> canceledAppointments)
    {
        ArgumentNullException.ThrowIfNull(customer);
        ArgumentNullException.ThrowIfNull(canceledAppointments);

        // Cliente e agendamentos são rastreados: um único SaveChangesAsync grava tudo na mesma transação.
        await context.SaveChangesAsync();
    }

    private static bool IsUniqueViolation(DbUpdateException ex)
        => ex.InnerException is MySqlException mySqlEx
           && mySqlEx.Number == 1062;
}
