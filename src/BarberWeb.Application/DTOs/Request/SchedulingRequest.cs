using System.ComponentModel.DataAnnotations;

namespace BarberWeb.Application.DTOs.Request;

/// <summary>
/// Pedido de agendamento. Data e horário são locais da barbearia, no mesmo formato
/// devolvido pela consulta de horários disponíveis.
/// </summary>
public class SchedulingRequest
{
    /// <summary>Identifica o cliente enquanto não há autenticação; depois virá do token.</summary>
    [Required(ErrorMessage = "Customer email is required.")]
    [EmailAddress(ErrorMessage = "Customer email is not a valid email address.")]
    [StringLength(60, MinimumLength = 5, ErrorMessage = "Customer email must be between 5 and 60 characters.")]
    public string CustomerEmail { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "ProfessionalId must be greater than zero.")]
    public int ProfessionalId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "ServiceId must be greater than zero.")]
    public int ServiceId { get; set; }

    [Required(ErrorMessage = "Date is required.")]
    public DateOnly? Date { get; set; }

    [Required(ErrorMessage = "Start time is required.")]
    public TimeOnly? StartTime { get; set; }
}
