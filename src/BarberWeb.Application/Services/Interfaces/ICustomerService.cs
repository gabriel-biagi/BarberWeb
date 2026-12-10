using BarberWeb.Application.Common;
using BarberWeb.Application.DTOs.Request;
using BarberWeb.Application.DTOs.Response;

namespace BarberWeb.Application.Services.Interfaces;

public interface ICustomerService
{
    Task<Result<CustomerResponse>> GetByIdAsync(int id);

    /// <summary>Busca o cliente ativo pelo email (espaços nas pontas são ignorados).</summary>
    Task<Result<CustomerResponse>> GetByEmailAsync(string email);
    Task<Result<List<CustomerResponse>>> GetAllAsync();
    Task<Result<CustomerResponse>> CreateAsync(CustomerRequest request);

    /// <summary>Substitui nome, email e telefone do cliente.</summary>
    Task<Result<CustomerResponse>> UpdateAsync(int id, CustomerRequest request);

    /// <summary>
    /// Desativa o cliente. Com agendamentos futuros, falha a menos que <paramref name="confirmCancellation"/> seja verdadeiro.
    /// </summary>
    Task<Result> DeleteAsync(int id, bool confirmCancellation = false);
}
