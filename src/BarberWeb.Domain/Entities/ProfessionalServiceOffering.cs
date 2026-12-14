
using BarberWeb.Domain.Exception;

namespace BarberWeb.Domain.Entities
{
    public class ProfessionalServiceOffering
    {
        public int Id { get; private set; }
        public Professional Professional { get; private set; }
        public int ProfessionalId { get; private set; }
        public Service Service { get; private set; }
        public int ServiceId { get; private set; }

        public decimal Price { get; private set; }
        public TimeSpan Time { get; private set; }

        /// <summary>
        /// Instante da desativação (exclusão lógica). Nulo enquanto a oferta está ativa.
        /// A linha é mantida porque agendamentos antigos continuam apontando para ela.
        /// </summary>
        public DateTimeOffset? DeletedAt { get; private set; }

        public bool IsDeleted => DeletedAt.HasValue;

        private ProfessionalServiceOffering() { }

        /// <summary>
        /// Substitui preço e duração, aplicando as mesmas regras da criação.
        /// Se algum valor for inválido, nada é alterado. Falha se a oferta estiver desativada.
        /// </summary>
        public void Update(decimal price, TimeSpan time)
        {
            if (IsDeleted)
            {
                throw new BusinessException("Cannot update a deactivated service offering.");
            }

            ValidatePriceAndTime(price, time);

            Price = price;
            Time = time;
        }

        /// <summary>Desativa a oferta de forma permanente (exclusão lógica). Falha se já estiver desativada.</summary>
        public void Deactivate(DateTimeOffset now)
        {
            if (IsDeleted)
            {
                throw new BusinessException("Service offering is already deactivated.");
            }

            DeletedAt = now;
        }

        public ProfessionalServiceOffering(Professional professional, Service service, decimal price, TimeSpan time)
        {
            ArgumentNullException.ThrowIfNull(professional);
            ArgumentNullException.ThrowIfNull(service);
            ValidatePriceAndTime(price, time);

            Professional = professional;
            ProfessionalId = professional.Id;
            Service = service;
            ServiceId = service.Id;
            Price = price;
            Time = time;
        }

        private static void ValidatePriceAndTime(decimal price, TimeSpan time)
        {
            if (CheckInvalidPrice(price))
            {
                throw new InvalidInputException("Price must be between 0.01 and 9999.99");
            }

            if (time <= TimeSpan.Zero)
            {
                throw new InvalidInputException("Service duration (time) must be greater than zero.");
            }
        }

        private static bool CheckInvalidPrice(decimal price)
        {
            return (price < 0.01m || price > 9999.99m);
        }
    }
}
