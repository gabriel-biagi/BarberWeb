using BarberWeb.Domain.Entities;

namespace BarberWeb.Domain.Interfaces;

public interface ICustomerRepository
{
    /// <summary>
    /// Busca o cliente com rastreamento, para que alterações feitas na entidade
    /// possam ser persistidas por <see cref="UpdateAsync"/> ou <see cref="DeactivateAsync"/>.
    /// </summary>
    Task<Customer?> GetByIdAsync(int id);

    /// <summary>
    /// Busca o cliente ativo pelo email, com rastreamento: o cliente pode entrar no grafo de um novo
    /// agendamento e, sem rastreamento, o EF tentaria inseri-lo de novo.
    /// A comparação segue a collation da coluna (no padrão do MySQL 8, ignora maiúsculas).
    /// </summary>
    Task<Customer?> GetByEmailAsync(string email);

    Task<List<Customer>> GetAllAsync();

    /// <exception cref="Exception.UniqueConstraintViolationException">Email ou telefone já cadastrado.</exception>
    Task<Customer> CreateAsync(Customer customer);

    /// <summary>Persiste as alterações de um cliente carregado por <see cref="GetByIdAsync"/>.</summary>
    /// <exception cref="Exception.UniqueConstraintViolationException">Email ou telefone já cadastrado.</exception>
    Task UpdateAsync(Customer customer);

    /// <summary>
    /// Persiste, em uma única transação, a desativação do cliente e o cancelamento dos agendamentos
    /// (ambos já aplicados em entidades rastreadas pelo mesmo contexto de persistência).
    /// </summary>
    Task DeactivateAsync(Customer customer, IReadOnlyCollection<SchedulingHours> canceledAppointments);
}
