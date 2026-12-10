namespace BarberWeb.Application.DTOs.Response;

public class SchedulingResponse
{
    public int Id { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string ProfessionalName { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public decimal Price { get; set; }

    /// <summary>Início em UTC.</summary>
    public DateTimeOffset StartDate { get; set; }

    /// <summary>Fim em UTC.</summary>
    public DateTimeOffset EndDate { get; set; }
}
