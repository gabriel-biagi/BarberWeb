using BarberWeb.Domain.Entities;
using Xunit;

namespace BarberWeb.Domain.Tests.Entities
{
    public class OpeningHoursTests
    {
        [Theory]
        [InlineData("20:00", 60, true)]   // começa no início do bloco
        [InlineData("22:00", 60, true)]   // termina no limite
        [InlineData("22:30", 60, false)]  // passa do fim
        [InlineData("23:00", 120, false)] // atravessaria a meia-noite
        [InlineData("19:30", 60, false)]  // começa antes do bloco
        [InlineData("21:00", 0, false)]   // duração inválida
        public void Fits_ShouldRequireTheWholeAppointmentInsideTheBlock(string start, int minutes, bool expected)
        {
            var professional = new Professional("Carlos Silva", "carlos@email.com", "+5511977776666");
            var block = new OpeningHours(professional, DayOfWeek.Monday, new TimeOnly(20, 0), new TimeOnly(23, 0));

            var fits = block.Fits(TimeOnly.Parse(start), TimeSpan.FromMinutes(minutes));

            Assert.Equal(expected, fits);
        }
    }
}
