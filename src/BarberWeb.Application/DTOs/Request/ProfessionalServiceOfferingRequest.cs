using System.ComponentModel.DataAnnotations;
using BarberWeb.Application.Common;

namespace BarberWeb.Application.DTOs.Request;


public class ProfessionalServiceOfferingRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "ServiceId must be greater than zero.")]
    public int ServiceId { get; set; }

    [DecimalRange("0.01", "9999.99", ErrorMessage = "Price must be between 0.01 and 9999.99.")]
    public decimal Price { get; set; }
    
    [Range(1, 1439, ErrorMessage = "Duration must be between 1 and 1439 minutes.")]
    public int DurationMinutes { get; set; }
}
