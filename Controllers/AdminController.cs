using EDSG.Data;
using EDSG.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EDSG.Controllers
{
    [Authorize(Roles = "Admin")]
    public class AdminController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly ILogger<AdminController> _logger;

        public AdminController(AppDbContext context, UserManager<ApplicationUser> userManager, ILogger<AdminController> logger)
        {
            _context = context;
            _userManager = userManager;
            _logger = logger;
        }

        // GET: Admin/Index
        public async Task<IActionResult> Index()
        {
            var stats = new AdminStatsViewModel
            {
                TotalUsers = await _context.Users.CountAsync(),
                TotalProfessionals = await _context.Users.CountAsync(u => u.Categoria != null),
                TotalServices = await _context.Servicos.CountAsync(),
                PendingServices = await _context.Servicos.CountAsync(s => s.Estado == EstadoServico.Pendente),
                ActiveServices = await _context.Servicos.CountAsync(s => s.Estado == EstadoServico.Aceite || s.Estado == EstadoServico.EmProgresso),
                CompletedServices = await _context.Servicos.CountAsync(s => s.Estado == EstadoServico.Concluido),
                PendingReports = await _context.Denuncias.CountAsync(d => d.Estado == EstadoDenuncia.Pendente),

                RecentUsers = await _context.Users
                    .OrderByDescending(u => u.DataRegistro)
                    .Take(10)
                    .ToListAsync(),

                RecentServices = await _context.Servicos
                    .Include(s => s.Cliente)
                    .Include(s => s.Profissional)
                    .OrderByDescending(s => s.DataSolicitacao)
                    .Take(10)
                    .ToListAsync()
            };

            return View(stats);
        }

        // GET: Admin/Users - CORRIGIDO (case-insensitive)
        public async Task<IActionResult> Users(string? search, string? role, bool? active)
        {
            var query = _context.Users.AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                var searchLower = search.ToLower();
                query = query.Where(u =>
                    EF.Functions.Like(u.Nome.ToLower(), $"%{searchLower}%") ||
                    EF.Functions.Like(u.Email.ToLower(), $"%{searchLower}%") ||
                    (u.Localizacao != null && EF.Functions.Like(u.Localizacao.ToLower(), $"%{searchLower}%")));
            }

            if (role == "professional")
            {
                query = query.Where(u => u.Categoria != null);
            }
            else if (role == "client")
            {
                query = query.Where(u => u.Categoria == null);
            }

            if (active.HasValue)
            {
                query = query.Where(u => u.IsActive == active.Value);
            }

            var users = await query.ToListAsync();

            // Criar ViewModel para mostrar se o utilizador é Admin
            var userViewModels = new List<UserAdminViewModel>();
            foreach (var user in users)
            {
                var isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
                userViewModels.Add(new UserAdminViewModel
                {
                    User = user,
                    IsAdmin = isAdmin,
                    DiasDesdeRegistro = (int)(DateTime.UtcNow - user.DataRegistro).TotalDays
                });
            }

            ViewBag.Search = search;
            ViewBag.Role = role;
            ViewBag.Active = active;

            return View(userViewModels.OrderByDescending(u => u.User.DataRegistro).ToList());
        }

        // POST: Admin/ToggleUserStatus/{id} - CORRIGIDO (logout imediato)
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleUserStatus(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            user.IsActive = !user.IsActive;

            var result = await _userManager.UpdateAsync(user);

            if (result.Succeeded)
            {
                // SE O UTILIZADOR FOI DESATIVADO, FORÇAR LOGOUT
                if (!user.IsActive)
                {
                    // Invalidar todos os tokens/sessões do utilizador
                    await _userManager.UpdateSecurityStampAsync(user);

                    // Registrar no log
                    _logger.LogWarning($"Conta do utilizador {user.Email} foi desativada pelo administrador.");
                }

                TempData["SuccessMessage"] = $"Estado do utilizador {user.Email} alterado para {(user.IsActive ? "Ativo" : "Inativo")}";
            }
            else
            {
                TempData["ErrorMessage"] = "Erro ao alterar o estado do utilizador";
            }

            return RedirectToAction(nameof(Users));
        }

        // POST: Admin/ToggleAdminRole/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleAdminRole(string id)
        {
            var user = await _userManager.FindByIdAsync(id);
            if (user == null)
            {
                return NotFound();
            }

            if (await _userManager.IsInRoleAsync(user, "Admin"))
            {
                await _userManager.RemoveFromRoleAsync(user, "Admin");
                user.IsAdmin = false;
                TempData["SuccessMessage"] = $"Privilégios de administrador removidos de {user.Email}";
            }
            else
            {
                await _userManager.AddToRoleAsync(user, "Admin");
                user.IsAdmin = true;
                TempData["SuccessMessage"] = $"Privilégios de administrador concedidos a {user.Email}";
            }

            await _userManager.UpdateAsync(user);

            return RedirectToAction(nameof(Users));
        }

        // GET: Admin/ServicosProfissionais - CORRIGIDO (case-insensitive)
        public async Task<IActionResult> ServicosProfissionais(string? search, string? categoria, bool? ativo)
        {
            var query = _context.ServicosProfissionais
                .Include(sp => sp.Profissional)
                .Include(sp => sp.ExemplosTrabalhos)
                .AsQueryable();

            if (!string.IsNullOrEmpty(search))
            {
                var searchLower = search.ToLower();
                query = query.Where(sp =>
                    EF.Functions.Like(sp.Nome.ToLower(), $"%{searchLower}%") ||
                    (sp.Descricao != null && EF.Functions.Like(sp.Descricao.ToLower(), $"%{searchLower}%")) ||
                    EF.Functions.Like(sp.Profissional.Nome.ToLower(), $"%{searchLower}%") ||
                    EF.Functions.Like(sp.Profissional.Email.ToLower(), $"%{searchLower}%"));
            }

            if (!string.IsNullOrEmpty(categoria))
            {
                query = query.Where(sp => sp.Categoria == categoria);
            }

            if (ativo.HasValue)
            {
                query = query.Where(sp => sp.IsAtivo == ativo.Value);
            }

            var servicos = await query
                .OrderByDescending(sp => sp.DataCriacao)
                .ToListAsync();

            ViewBag.Search = search;
            ViewBag.Categoria = categoria;
            ViewBag.Ativo = ativo;

            return View(servicos);
        }

        // POST: Admin/ToggleServicoProfissionalStatus/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleServicoProfissionalStatus(int id)
        {
            var servico = await _context.ServicosProfissionais.FindAsync(id);
            if (servico == null)
            {
                return NotFound();
            }

            servico.IsAtivo = !servico.IsAtivo;
            servico.DataAtualizacao = DateTime.UtcNow;

            _context.ServicosProfissionais.Update(servico);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Serviço profissional {(servico.IsAtivo ? "ativado" : "desativado")} com sucesso";
            return RedirectToAction(nameof(ServicosProfissionais));
        }

        // GET: Admin/Reports
        public async Task<IActionResult> Reports(EstadoDenuncia? status)
        {
            var query = _context.Denuncias
                .Include(d => d.Denunciante)
                .Include(d => d.Denunciado)
                .Include(d => d.Servico)
                .AsQueryable();

            if (status.HasValue)
            {
                query = query.Where(d => d.Estado == status.Value);
            }

            var reports = await query
                .OrderByDescending(d => d.DataDenuncia)
                .ToListAsync();

            ViewBag.Status = status;
            return View(reports);
        }

        // GET: Admin/ReportDetails/{id}
        public async Task<IActionResult> ReportDetails(int id)
        {
            var report = await _context.Denuncias
                .Include(d => d.Denunciante)
                .Include(d => d.Denunciado)
                .Include(d => d.Servico)
                .FirstOrDefaultAsync(d => d.Id == id);

            if (report == null)
            {
                return NotFound();
            }

            return View(report);
        }

        // POST: Admin/UpdateReportStatus/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UpdateReportStatus(int id, EstadoDenuncia status, string? adminNotes)
        {
            var report = await _context.Denuncias.FindAsync(id);
            if (report == null)
            {
                return NotFound();
            }

            report.Estado = status;
            report.NotasAdmin = adminNotes;
            report.DataResolucao = DateTime.UtcNow;

            _context.Denuncias.Update(report);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Estado da denúncia atualizado com sucesso";
            return RedirectToAction(nameof(ReportDetails), new { id });
        }

        // GET: Admin/Services - CORRIGIDO (case-insensitive)
        public async Task<IActionResult> Services(EstadoServico? status, string? search)
        {
            var query = _context.Servicos
                .Include(s => s.Cliente)
                .Include(s => s.Profissional)
                .AsQueryable();

            if (status.HasValue)
            {
                query = query.Where(s => s.Estado == status.Value);
            }

            if (!string.IsNullOrEmpty(search))
            {
                var searchLower = search.ToLower();
                query = query.Where(s =>
                    EF.Functions.Like(s.Titulo.ToLower(), $"%{searchLower}%") ||
                    (s.Descricao != null && EF.Functions.Like(s.Descricao.ToLower(), $"%{searchLower}%")) ||
                    EF.Functions.Like(s.Cliente.Nome.ToLower(), $"%{searchLower}%") ||
                    EF.Functions.Like(s.Profissional.Nome.ToLower(), $"%{searchLower}%"));
            }

            var services = await query
                .OrderByDescending(s => s.DataSolicitacao)
                .ToListAsync();

            ViewBag.Status = status;
            ViewBag.Search = search;
            return View(services);
        }

        // POST: Admin/DeleteService/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteService(int id)
        {
            var service = await _context.Servicos
                .Include(s => s.Avaliacao)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (service == null)
            {
                return NotFound();
            }

            // Apagar avaliação relacionada, se existir
            if (service.Avaliacao != null)
            {
                _context.Avaliacoes.Remove(service.Avaliacao);
            }

            _context.Servicos.Remove(service);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Serviço eliminado com sucesso";
            return RedirectToAction(nameof(Services));
        }

        // GET: Admin/SystemStats
        public async Task<IActionResult> SystemStats()
        {
            var now = DateTime.UtcNow;
            var startOfMonth = new DateTime(now.Year, now.Month, 1);

            // Carregar dados para memória
            var servicosConcluidos = await _context.Servicos
                .Where(s => s.Estado == EstadoServico.Concluido)
                .ToListAsync();

            var avaliacoes = await _context.Avaliacoes.ToListAsync();

            var servicosProfissionais = await _context.ServicosProfissionais
                .Include(sp => sp.Profissional)
                .ToListAsync();

            var users = await _context.Users
                .Where(u => u.Categoria != null)
                .ToListAsync();

            // Buscar todos os utilizadores para contagem de premium (fazemos em memória)
            var allUsers = await _context.Users.ToListAsync();

            int premiumUsers = allUsers.Count(u =>
                u.IsPremium &&
                u.PremiumExpiryDate.HasValue &&
                u.PremiumExpiryDate.Value > DateTime.UtcNow);

            // CALCULAR PREÇO MÉDIO CORRETAMENTE
            double averagePrice = 0;
            decimal totalRevenue = 0;
            decimal revenueThisMonth = 0;

            if (servicosConcluidos.Any())
            {
                // Filtrar apenas serviços com preço > 1€ (ignorar testes/valores muito baixos)
                var servicosValidos = servicosConcluidos.Where(s => s.PrecoAcordado > 1).ToList();

                if (servicosValidos.Any())
                {
                    averagePrice = (double)servicosValidos.Average(s => s.PrecoAcordado);
                    totalRevenue = servicosValidos.Sum(s => s.PrecoAcordado);
                    revenueThisMonth = servicosValidos
                        .Where(s => s.DataConclusaoFinal.HasValue && s.DataConclusaoFinal.Value >= startOfMonth)
                        .Sum(s => s.PrecoAcordado);
                }
                else
                {
                    averagePrice = (double)servicosConcluidos.Average(s => s.PrecoAcordado);
                    totalRevenue = servicosConcluidos.Sum(s => s.PrecoAcordado);
                    revenueThisMonth = servicosConcluidos
                        .Where(s => s.DataConclusaoFinal.HasValue && s.DataConclusaoFinal.Value >= startOfMonth)
                        .Sum(s => s.PrecoAcordado);
                }
            }

            // CALCULAR PREÇO MÉDIO DOS SERVIÇOS PROFISSIONAIS (por categoria)
            var servicosProfissionaisPorCategoria = servicosProfissionais
                .Where(sp => sp.Preco > 0) // Ignorar preços zero
                .GroupBy(sp => sp.Categoria ?? "Sem Categoria")
                .Select(g => new CategoryStat
                {
                    Category = g.Key,
                    Count = g.Count(),
                    AveragePrice = (decimal)g.Average(sp => (double)sp.Preco)
                })
                .OrderByDescending(c => c.Count)
                .Take(10)
                .ToList();

            // CALCULAR PREÇO MÉDIO DOS PROFISSIONAIS (por categoria)
            var categoryStats = users
                .Where(u => u.PrecoBase.HasValue && u.PrecoBase.Value > 0) // Ignorar preços zero
                .GroupBy(u => u.Categoria ?? "Sem Categoria")
                .Select(g => new CategoryStat
                {
                    Category = g.Key,
                    Count = g.Count(),
                    AveragePrice = (decimal)g.Average(u => (double)(u.PrecoBase ?? 0))
                })
                .OrderByDescending(c => c.Count)
                .Take(10)
                .ToList();

            var stats = new SystemStatsViewModel
            {
                // User Statistics
                TotalUsers = allUsers.Count,
                ActiveUsers = allUsers.Count(u => u.IsActive),
                PremiumUsers = premiumUsers,
                Professionals = allUsers.Count(u => u.Categoria != null),

                // Service Statistics
                TotalServices = await _context.Servicos.CountAsync(),
                ServicesThisMonth = await _context.Servicos
                    .CountAsync(s => s.DataSolicitacao >= startOfMonth),
                AverageServicePrice = (double)Math.Round((decimal)averagePrice, 2),

                // Financial Statistics
                TotalRevenue = Math.Round(totalRevenue, 2),
                RevenueThisMonth = Math.Round(revenueThisMonth, 2),

                // Rating Statistics
                AverageRating = avaliacoes.Any()
                    ? Math.Round(avaliacoes.Average(a => (double)a.Nota), 1)
                    : 0,
                TotalRatings = avaliacoes.Count,

                // Recent Growth
                NewUsersThisMonth = await _context.Users
                    .CountAsync(u => u.DataRegistro >= startOfMonth),

                // Category Distribution (Profissionais por Categoria)
                CategoryStats = categoryStats,

                // Serviços Profissionais Stats
                TotalServicosProfissionais = servicosProfissionais.Count,
                ServicosProfissionaisAtivos = servicosProfissionais.Count(sp => sp.IsAtivo),
                ServicosProfissionaisPorCategoria = servicosProfissionaisPorCategoria,

                // Portfolio Items Stats
                TotalPortfolioItems = await _context.PortfolioItems.CountAsync(),
                ActivePortfolioItems = await _context.PortfolioItems.CountAsync(pi => pi.IsAtivo),

                // Propriedades adicionais
                MonthlyRevenue = Math.Round(revenueThisMonth, 2),
                MonthlyUserGrowth = await _context.Users
                    .CountAsync(u => u.DataRegistro >= startOfMonth)
            };

            return View(stats);
        }

        // GET: Admin/PortfolioItems - CORRIGIDO (case-insensitive)
        public async Task<IActionResult> PortfolioItems(int? servicoProfissionalId, string? search)
        {
            var query = _context.PortfolioItems
                .Include(pi => pi.Profissional)
                .Include(pi => pi.ServicoProfissional)
                .AsQueryable();

            if (servicoProfissionalId.HasValue)
            {
                query = query.Where(pi => pi.ServicoProfissionalId == servicoProfissionalId.Value);
            }

            if (!string.IsNullOrEmpty(search))
            {
                var searchLower = search.ToLower();
                query = query.Where(pi =>
                    EF.Functions.Like(pi.Titulo.ToLower(), $"%{searchLower}%") ||
                    (pi.Descricao != null && EF.Functions.Like(pi.Descricao.ToLower(), $"%{searchLower}%")) ||
                    EF.Functions.Like(pi.Profissional.Nome.ToLower(), $"%{searchLower}%") ||
                    (pi.ServicoProfissional != null && EF.Functions.Like(pi.ServicoProfissional.Nome.ToLower(), $"%{searchLower}%")));
            }

            var portfolioItems = await query
                .OrderByDescending(pi => pi.DataCriacao)
                .ToListAsync();

            ViewBag.ServicoProfissionalId = servicoProfissionalId;
            ViewBag.Search = search;

            return View(portfolioItems);
        }

        // POST: Admin/TogglePortfolioItemStatus/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> TogglePortfolioItemStatus(int id)
        {
            var portfolioItem = await _context.PortfolioItems.FindAsync(id);
            if (portfolioItem == null)
            {
                return NotFound();
            }

            portfolioItem.IsAtivo = !portfolioItem.IsAtivo;

            _context.PortfolioItems.Update(portfolioItem);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Item de portfólio {(portfolioItem.IsAtivo ? "ativado" : "desativado")} com sucesso";
            return RedirectToAction(nameof(PortfolioItems));
        }

        // GET: Admin/ViewUserProfile/{id}
        public async Task<IActionResult> ViewUserProfile(string id)
        {
            var user = await _context.Users
                .Include(u => u.ServicosComoCliente)
                    .ThenInclude(s => s.Profissional)
                .Include(u => u.ServicosComoProfissional)
                    .ThenInclude(s => s.Cliente)
                .Include(u => u.ServicosProfissionais)
                    .ThenInclude(sp => sp.ExemplosTrabalhos)
                .Include(u => u.AvaliacoesRecebidas)
                    .ThenInclude(a => a.Avaliador)
                .Include(u => u.AvaliacoesEnviadas)
                    .ThenInclude(a => a.Avaliado)
                .FirstOrDefaultAsync(u => u.Id == id);

            if (user == null)
            {
                return NotFound();
            }

            // Calcular estatísticas do utilizador
            ViewBag.TotalServicesAsClient = user.ServicosComoCliente?.Count ?? 0;
            ViewBag.TotalServicesAsProfessional = user.ServicosComoProfissional?.Count ?? 0;
            ViewBag.TotalProfessionalServices = user.ServicosProfissionais?.Count ?? 0;
            ViewBag.TotalRatingsReceived = user.AvaliacoesRecebidas?.Count ?? 0;
            ViewBag.AverageRating = user.AvaliacoesRecebidas != null && user.AvaliacoesRecebidas.Any()
                ? user.AvaliacoesRecebidas.Average(a => a.Nota).ToString("F1")
                : "N/A";
            ViewBag.IsAdmin = await _userManager.IsInRoleAsync(user, "Admin");

            return View(user);
        }

        // POST: Admin/SendMessageToUser/{id}
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SendMessageToUser(string id, string message, string subject = "Mensagem da Administração")
        {
            if (string.IsNullOrWhiteSpace(message))
            {
                TempData["ErrorMessage"] = "A mensagem não pode estar vazia";
                return RedirectToAction(nameof(ViewUserProfile), new { id });
            }

            var adminUser = await _userManager.GetUserAsync(User);
            var targetUser = await _userManager.FindByIdAsync(id);

            if (targetUser == null || adminUser == null)
            {
                return NotFound();
            }

            var adminMessage = new Mensagem
            {
                RemetenteId = adminUser.Id,
                DestinatarioId = targetUser.Id,
                Texto = $"**[{subject}]**\n\n{message}\n\n---\n*Esta é uma mensagem enviada pela administração do EDSG.*",
                DataEnvio = DateTime.UtcNow,
                IsLida = false
            };

            _context.Mensagens.Add(adminMessage);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = $"Mensagem enviada para {targetUser.Email}";
            return RedirectToAction(nameof(ViewUserProfile), new { id });
        }

        // GET: Admin/ServiceDetails/{id}
        public async Task<IActionResult> ServiceDetails(int id)
        {
            var servico = await _context.Servicos
                .Include(s => s.Cliente)
                .Include(s => s.Profissional)
                .Include(s => s.Avaliacao)
                    .ThenInclude(a => a.Avaliador)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (servico == null)
            {
                return NotFound();
            }

            return View(servico);
        }
    }

    // ViewModels for AdminController
    public class AdminStatsViewModel
    {
        public int TotalUsers { get; set; }
        public int TotalProfessionals { get; set; }
        public int TotalServices { get; set; }
        public int PendingServices { get; set; }
        public int ActiveServices { get; set; }
        public int CompletedServices { get; set; }
        public int PendingReports { get; set; }
        public List<ApplicationUser> RecentUsers { get; set; }
        public List<Servico> RecentServices { get; set; }
    }

    public class SystemStatsViewModel
    {
        // User Statistics
        public int TotalUsers { get; set; }
        public int ActiveUsers { get; set; }
        public int PremiumUsers { get; set; }
        public int Professionals { get; set; }

        // Service Statistics
        public int TotalServices { get; set; }
        public int ServicesThisMonth { get; set; }
        public double AverageServicePrice { get; set; }

        // Financial Statistics
        public decimal TotalRevenue { get; set; }
        public decimal RevenueThisMonth { get; set; }

        // Rating Statistics
        public double AverageRating { get; set; }
        public int TotalRatings { get; set; }

        // Recent Growth
        public int NewUsersThisMonth { get; set; }

        // Category Distribution
        public List<CategoryStat> CategoryStats { get; set; }

        // Serviços Profissionais Stats
        public int TotalServicosProfissionais { get; set; }
        public int ServicosProfissionaisAtivos { get; set; }
        public List<CategoryStat> ServicosProfissionaisPorCategoria { get; set; }

        // Portfolio Items Stats
        public int TotalPortfolioItems { get; set; }
        public int ActivePortfolioItems { get; set; }

        // Propriedades adicionais
        public decimal MonthlyRevenue { get; set; }
        public int MonthlyUserGrowth { get; set; }
    }

    public class CategoryStat
    {
        public string Category { get; set; }
        public int Count { get; set; }
        public decimal AveragePrice { get; set; }
    }

    public class UserAdminViewModel
    {
        public ApplicationUser User { get; set; }
        public bool IsAdmin { get; set; }
        public int DiasDesdeRegistro { get; set; }
    }
}