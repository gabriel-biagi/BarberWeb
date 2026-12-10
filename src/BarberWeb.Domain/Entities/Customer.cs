


using BarberWeb.Domain.Exception;
using BarberWeb.Domain.Validation;

namespace BarberWeb.Domain.Entities
{
    public class Customer
    {
        public int Id { get; set; }

        public string Name { get; private set; }

        public string Email { get; private set; }

        public string PhoneNumber { get; private set; }

        /// <summary>
        /// Instante da desativação (exclusão lógica). Nulo enquanto o cliente está ativo.
        /// A desativação é permanente: não existe reativação.
        /// </summary>
        public DateTimeOffset? DeletedAt { get; private set; }

        public bool IsDeleted => DeletedAt.HasValue;

        public List<SchedulingHours> SchedulingHours { get; private set; } = new List<SchedulingHours>();

        // Usado pelo EF na materialização: sem ele, o EF chamaria o construtor público e
        // revalidaria dados já gravados (telefones antigos ou anonimizados quebrariam as consultas).
        private Customer() { }


        public Customer(string name, string email, string phoneNumber)
        {
            Validate(name, email, phoneNumber);

            Name = name;
            Email = email;
            PhoneNumber = phoneNumber;
        }

        /// <summary>
        /// Substitui nome, email e telefone, aplicando as mesmas regras da criação.
        /// Se algum valor for inválido, nada é alterado.
        /// </summary>
        public void Update(string name, string email, string phoneNumber)
        {
            if (IsDeleted)
            {
                throw new BusinessException("Customer is already deactivated.");
            }

            Validate(name, email, phoneNumber);

            Name = name;
            Email = email;
            PhoneNumber = phoneNumber;
        }

        /// <summary>
        /// Desativa o cliente de forma permanente (exclusão lógica) e anonimiza email e telefone,
        /// liberando esses valores, protegidos por índice único, para um novo cadastro.
        /// O nome é mantido para preservar o histórico de agendamentos.
        /// </summary>
        public void Deactivate(DateTimeOffset now)
        {
            if (IsDeleted)
            {
                throw new BusinessException("Customer is already deactivated.");
            }

            if (Id <= 0)
            {
                throw new InvalidOperationException("Only a persisted customer can be deactivated.");
            }

            DeletedAt = now;
            Email = $"deleted-{Id}@removed.invalid"; // TLD .invalid é reservado e nunca resolve
            PhoneNumber = $"000{Id:D10}";            // 13 dígitos; nenhum DDD real começa com 000
        }

        private void Validate(string name, string email, string phoneNumber)
        {
            if (CheckInvalidName(name))
            {
                throw new InvalidInputException("Name must be between 3 and 60 characters.");
            }

            if (CheckInvalidEmail(email))
            {
                throw new InvalidInputException("Email must be between 5 and 60 characters.");
            }

            if (!PhoneNumberRules.IsValid(phoneNumber))
            {
                throw new InvalidInputException("Phone Number must be a valid Brazilian mobile number.");
            }
        }

        private bool CheckInvalidName(string field)
        {
            return (string.IsNullOrWhiteSpace(field) || field.Length < 3 || field.Length > 60) ;
        }

        private bool CheckInvalidEmail(string email)
        {
            return (string.IsNullOrWhiteSpace(email) || email.Length < 5 || email.Length > 60);
        }
    }
}
