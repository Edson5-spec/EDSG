using Microsoft.EntityFrameworkCore;
using EDSG.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;

namespace EDSG.Data {
    public class AppDbContext : IdentityDbContext<ApplicationUser> {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

        public AppDbContext() { }

        public DbSet<Mensagem> Mensagens { get; set; }
        public DbSet<Servico> Servicos { get; set; }
        public DbSet<Avaliacao> Avaliacoes { get; set; }
        public DbSet<Favorito> Favoritos { get; set; }
        public DbSet<Denuncia> Denuncias { get; set; }
        public DbSet<ServicoProfissional> ServicosProfissionais { get; set; }
        public DbSet<PortfolioItem> PortfolioItems { get; set; }
        public DbSet<PremiumTransaction> PremiumTransactions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder) {
            base.OnModelCreating(modelBuilder);

            // Configuração das relações para ApplicationUser
            modelBuilder.Entity<ApplicationUser>()
                .HasMany(u => u.ServicosComoCliente)
                .WithOne(s => s.Cliente)
                .HasForeignKey(s => s.ClienteId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ApplicationUser>()
                .HasMany(u => u.ServicosComoProfissional)
                .WithOne(s => s.Profissional)
                .HasForeignKey(s => s.ProfissionalId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ApplicationUser>()
                .HasMany(u => u.AvaliacoesRecebidas)
                .WithOne(a => a.Avaliado)
                .HasForeignKey(a => a.AvaliadoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ApplicationUser>()
                .HasMany(u => u.AvaliacoesEnviadas)
                .WithOne(a => a.Avaliador)
                .HasForeignKey(a => a.AvaliadorId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ApplicationUser>()
                .HasMany(u => u.MensagensEnviadas)
                .WithOne(m => m.Remetente)
                .HasForeignKey(m => m.RemetenteId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ApplicationUser>()
                .HasMany(u => u.MensagensRecebidas)
                .WithOne(m => m.Destinatario)
                .HasForeignKey(m => m.DestinatarioId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ApplicationUser>()
                .HasMany(u => u.FavoritadoPor)
                .WithOne(f => f.Profissional)
                .HasForeignKey(f => f.ProfissionalId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ApplicationUser>()
                .HasMany(u => u.Favoritos)
                .WithOne(f => f.Cliente)
                .HasForeignKey(f => f.ClienteId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ApplicationUser>()
                .HasMany(u => u.DenunciasEnviadas)
                .WithOne(d => d.Denunciante)
                .HasForeignKey(d => d.DenuncianteId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ApplicationUser>()
                .HasMany(u => u.ServicosProfissionais)
                .WithOne(sp => sp.Profissional)
                .HasForeignKey(sp => sp.ProfissionalId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ApplicationUser>()
                .HasMany(u => u.PortfolioItems)
                .WithOne(pi => pi.Profissional)
                .HasForeignKey(pi => pi.ProfissionalId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<ApplicationUser>()
                .HasMany(u => u.PremiumTransactions)
                .WithOne(pt => pt.User)
                .HasForeignKey(pt => pt.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            modelBuilder.Entity<ServicoProfissional>()
                .HasMany(sp => sp.ExemplosTrabalhos)
                .WithOne(pi => pi.ServicoProfissional)
                .HasForeignKey(pi => pi.ServicoProfissionalId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<PortfolioItem>()
                .Property(p => p.Tipo)
                .HasConversion<string>();

            modelBuilder.Entity<PortfolioItem>()
                .Property(p => p.MultiplosArquivos)
                .HasColumnType("TEXT");

            modelBuilder.Entity<PortfolioItem>()
                .HasOne(p => p.Profissional)
                .WithMany(u => u.PortfolioItems)
                .HasForeignKey(p => p.ProfissionalId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<PortfolioItem>()
                .HasOne(p => p.ServicoProfissional)
                .WithMany(sp => sp.ExemplosTrabalhos)
                .HasForeignKey(p => p.ServicoProfissionalId)
                .OnDelete(DeleteBehavior.SetNull);

            modelBuilder.Entity<Favorito>()
                .HasKey(f => new { f.ClienteId, f.ProfissionalId });

            modelBuilder.Entity<Mensagem>()
                .Property(m => m.DeletedForSender)
                .HasDefaultValue(false);

            modelBuilder.Entity<Mensagem>()
                .Property(m => m.DeletedForReceiver)
                .HasDefaultValue(false);

            modelBuilder.Entity<Servico>()
                .Property(s => s.Estado)
                .HasConversion<string>()
                .HasDefaultValue(EstadoServico.Pendente);

            modelBuilder.Entity<Denuncia>()
                .Property(d => d.Estado)
                .HasConversion<string>()
                .HasDefaultValue(EstadoDenuncia.Pendente);

            modelBuilder.Entity<Denuncia>()
                .Property(d => d.Tipo)
                .HasConversion<string>();

            modelBuilder.Entity<Avaliacao>()
                .HasOne(a => a.Servico)
                .WithOne(s => s.Avaliacao)
                .HasForeignKey<Avaliacao>(a => a.ServicoId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<Denuncia>()
                .HasOne(d => d.Servico)
                .WithMany()
                .HasForeignKey(d => d.ServicoId)
                .OnDelete(DeleteBehavior.SetNull)
                .IsRequired(false);

            modelBuilder.Entity<PremiumTransaction>()
                .Property(p => p.Amount)
                .HasPrecision(18, 2);

            modelBuilder.Entity<PremiumTransaction>()
                .Property(p => p.Status)
                .HasConversion<string>()
                .HasDefaultValue("pending");

            modelBuilder.Entity<PremiumTransaction>()
                .Property(p => p.TransactionDate)
                .HasDefaultValueSql("GETUTCDATE()");

            modelBuilder.Entity<PremiumTransaction>()
                .HasIndex(p => p.UserId);

            modelBuilder.Entity<PremiumTransaction>()
                .HasIndex(p => p.TransactionDate);

            modelBuilder.Entity<PremiumTransaction>()
                .HasIndex(p => p.Status);

            modelBuilder.Entity<PremiumTransaction>()
                .HasIndex(p => p.PaymentReference)
                .IsUnique();

            modelBuilder.Entity<ApplicationUser>()
                .Property(u => u.IsPremium)
                .HasDefaultValue(false);

            modelBuilder.Entity<ApplicationUser>()
                .Property(u => u.IsActive)
                .HasDefaultValue(true);

            modelBuilder.Entity<ApplicationUser>()
                .Property(u => u.DataRegistro)
                .HasDefaultValueSql("GETUTCDATE()");

            // NOVA CONFIGURAÇÃO: AutoRenew
            modelBuilder.Entity<ApplicationUser>()
                .Property(u => u.AutoRenew)
                .HasDefaultValue(true);

            // Índices para busca de categorias
            modelBuilder.Entity<ServicoProfissional>()
                .HasIndex(sp => sp.Categoria);

            modelBuilder.Entity<ServicoProfissional>()
                .HasIndex(sp => new { sp.ProfissionalId, sp.IsAtivo, sp.Categoria });

            modelBuilder.Entity<ApplicationUser>()
                .HasIndex(u => new { u.Categoria, u.IsActive });

            // Indexes existentes
            modelBuilder.Entity<Servico>()
                .HasIndex(s => s.Estado);

            modelBuilder.Entity<Servico>()
                .HasIndex(s => s.ClienteId);

            modelBuilder.Entity<Servico>()
                .HasIndex(s => s.ProfissionalId);

            modelBuilder.Entity<Mensagem>()
                .HasIndex(m => m.DestinatarioId);

            modelBuilder.Entity<Mensagem>()
                .HasIndex(m => m.RemetenteId);

            modelBuilder.Entity<Mensagem>()
                .HasIndex(m => m.IsLida);

            modelBuilder.Entity<Avaliacao>()
                .HasIndex(a => a.AvaliadoId);

            modelBuilder.Entity<ApplicationUser>()
                .HasIndex(u => u.Categoria);

            modelBuilder.Entity<ApplicationUser>()
                .HasIndex(u => u.IsActive);

            modelBuilder.Entity<ApplicationUser>()
                .HasIndex(u => u.IsPremium);

            modelBuilder.Entity<ApplicationUser>()
                .HasIndex(u => u.PremiumExpiryDate);

            modelBuilder.Entity<PortfolioItem>()
                .HasIndex(p => p.ProfissionalId);

            modelBuilder.Entity<PortfolioItem>()
                .HasIndex(p => p.ServicoProfissionalId);

            modelBuilder.Entity<PortfolioItem>()
                .HasIndex(p => p.IsAtivo);

            modelBuilder.Entity<PortfolioItem>()
                .HasIndex(p => p.IsFeatured);

            modelBuilder.Entity<PortfolioItem>()
                .HasIndex(p => p.Tipo);
        }

        public async Task<Dictionary<string, int>> GetDatabaseStats() {
            return new Dictionary<string, int> {
                ["Users"] = await Users.CountAsync(),
                ["Services"] = await Servicos.CountAsync(),
                ["Messages"] = await Mensagens.CountAsync(),
                ["Ratings"] = await Avaliacoes.CountAsync(),
                ["ProfessionalServices"] = await ServicosProfissionais.CountAsync(),
                ["PortfolioItems"] = await PortfolioItems.CountAsync(),
                ["PremiumTransactions"] = await PremiumTransactions.CountAsync(),
                ["ActivePremium"] = await Users.CountAsync(u => u.IsPremium),
                ["ExpiredPremium"] = await Users.CountAsync(u => u.IsPremium && u.PremiumExpiryDate < DateTime.UtcNow)
            };
        }

        public async Task<PremiumStats> GetPremiumStats() {
            var now = DateTime.UtcNow;
            var startOfMonth = new DateTime(now.Year, now.Month, 1);

            return new PremiumStats {
                TotalPremiumUsers = await Users.CountAsync(u => u.IsPremium),
                ActiveSubscriptions = await Users.CountAsync(u => u.IsPremium && u.PremiumExpiryDate > now),
                NewThisMonth = await Users.CountAsync(u => u.IsPremium && u.LastPremiumUpdate >= startOfMonth),
                TotalRevenue = await PremiumTransactions
                    .Where(t => t.Status == "completed")
                    .SumAsync(t => t.Amount),
                MonthlyRevenue = await PremiumTransactions
                    .Where(t => t.Status == "completed" && t.TransactionDate >= startOfMonth)
                    .SumAsync(t => t.Amount)
            };
        }
    }

    public class PremiumStats {
        public int TotalPremiumUsers { get; set; }
        public int ActiveSubscriptions { get; set; }
        public int NewThisMonth { get; set; }
        public decimal TotalRevenue { get; set; }
        public decimal MonthlyRevenue { get; set; }
        public decimal AverageRevenuePerUser => TotalPremiumUsers > 0 ? TotalRevenue / TotalPremiumUsers : 0;
    }
}