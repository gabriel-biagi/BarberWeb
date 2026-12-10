
using BarberWeb.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BarberWeb.Infrastructure.Context
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<Customer> Customers { get; set; }
        public DbSet<Professional> Professionals { get; set; }
        public DbSet<SchedulingHours> Appointments { get; set; }
        public DbSet<ProfessionalServiceOffering> ProfessionalOfferings { get; set; }
        public DbSet<OpeningHours> OpeningHours { get; set; }
        public DbSet<Service> Services { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Coluna gerada pelo banco: 1 enquanto o agendamento está ativo e NULL quando cancelado.
            // O índice único do MySQL aceita vários NULL, então um cancelado não bloqueia o horário.
            // O índice barra apenas início e fim idênticos, não qualquer sobreposição.
            modelBuilder.Entity<SchedulingHours>()
                .Property<int?>("ActiveSlot")
                .HasComputedColumnSql("CASE WHEN `CanceledAt` IS NULL THEN 1 ELSE NULL END", stored: true);
            modelBuilder.Entity<SchedulingHours>()
                .HasIndex("ProfessionalId", "StartDate", "EndDate", "ActiveSlot")
                .IsUnique();
            // Mesma técnica do ActiveSlot: 1 enquanto a oferta está ativa e NULL quando desativada,
            // para que uma oferta desativada não impeça o profissional de voltar a oferecer o serviço.
            // Sem filtro global de DeletedAt: agendamentos antigos fazem Include da oferta e sumiriam
            // das consultas (inclusive da checagem de sobreposição) se ela fosse filtrada.
            modelBuilder.Entity<ProfessionalServiceOffering>()
                .Property<int?>("ActiveOffering")
                .HasComputedColumnSql("CASE WHEN `DeletedAt` IS NULL THEN 1 ELSE NULL END", stored: true);
            modelBuilder.Entity<ProfessionalServiceOffering>()
                .HasIndex("ProfessionalId", "ServiceId", "ActiveOffering")
                .IsUnique();
            modelBuilder.Entity<ProfessionalServiceOffering>().Property(o => o.Price).HasPrecision(6, 2);

            modelBuilder.Entity<Professional>().HasIndex(p => p.Email).IsUnique();
            modelBuilder.Entity<Professional>().HasIndex(p => p.PhoneNumber).IsUnique();

            // varchar em vez de longtext: o MySQL não indexa longtext sem prefixo.
            // A unicidade do nome segue a collation da coluna (no padrão do MySQL 8, ignora
            // maiúsculas e acentos: "Corte" e "córte" são considerados iguais).
            modelBuilder.Entity<Service>().Property(s => s.Name).HasMaxLength(Service.NameMaxLength);
            modelBuilder.Entity<Service>().Property(s => s.Description).HasMaxLength(Service.DescriptionMaxLength);
            modelBuilder.Entity<Service>().HasIndex(s => s.Name).IsUnique();

            // varchar em vez de longtext, para permitir os índices únicos.
            modelBuilder.Entity<Customer>().Property(c => c.Name).HasMaxLength(60);
            modelBuilder.Entity<Customer>().Property(c => c.Email).HasMaxLength(60);
            modelBuilder.Entity<Customer>().Property(c => c.PhoneNumber).HasMaxLength(20);
            modelBuilder.Entity<Customer>().HasIndex(c => c.Email).IsUnique();
            modelBuilder.Entity<Customer>().HasIndex(c => c.PhoneNumber).IsUnique();

            // Exclusão lógica de clientes, com o mesmo comportamento da de profissionais.
            modelBuilder.Entity<Customer>().HasQueryFilter(c => c.DeletedAt == null);

            // Evita que a exclusão física de um cliente apague o histórico de agendamentos.
            modelBuilder.Entity<SchedulingHours>()
                .HasOne(s => s.Customer)
                .WithMany(c => c.SchedulingHours)
                .HasForeignKey(s => s.CustomerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Exclusão lógica: profissionais desativados somem das consultas.
            // Use IgnoreQueryFilters() quando o histórico for necessário.
            // Como Professional é o lado obrigatório de OpeningHours e ProfessionalServiceOffering,
            // o EF registra um aviso de modelo (filtro em relação obrigatória). Consultas com Include de
            // Professional não retornam registros de profissionais desativados (comportamento desejado).
            modelBuilder.Entity<Professional>().HasQueryFilter(p => p.DeletedAt == null);

            // Evita que a exclusão física de um profissional apague horários e ofertas
            // (e, por consequência, agendamentos) em cascata.
            modelBuilder.Entity<OpeningHours>()
                .HasOne(o => o.Professional)
                .WithMany()
                .HasForeignKey(o => o.ProfessionalId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ProfessionalServiceOffering>()
                .HasOne(o => o.Professional)
                .WithMany()
                .HasForeignKey(o => o.ProfessionalId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}
