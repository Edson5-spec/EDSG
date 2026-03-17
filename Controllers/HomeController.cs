using EDSG.Data;
using EDSG.Models;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics;
using System.Globalization;
using System.Security.Claims;

namespace EDSG.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly AppDbContext _context;

        public HomeController(ILogger<HomeController> logger, AppDbContext context)
        {
            _logger = logger;
            _context = context;
        }

        // GET: Home/Index
        public async Task<IActionResult> Index()
        {
            var viewModel = new HomeViewModel
            {
                TotalServicos = await _context.Servicos.CountAsync(),
                TotalProfissionais = await _context.Users.CountAsync(u =>
                    (u.Categoria != null || _context.ServicosProfissionais.Any(sp => sp.ProfissionalId == u.Id))
                    && u.IsActive),
                MelhoresAvaliados = await GetMelhoresAvaliados(),
                ServicosRecentes = await GetServicosRecentes()
            };

            return View(viewModel);
        }

        // GET: Home/Procurar - VERSÃO COMPLETAMENTE CORRIGIDA
        public async Task<IActionResult> Procurar(string? categoria, string? localizacao, string? termo,
            int? precoMin, int? precoMax, int? ratingFilter, bool? premiumOnly, int pagina = 1, int? porPagina = 6)
        {
            const int profissionaisPorPaginaPadrao = 6;
            int profissionaisPorPagina = porPagina ?? profissionaisPorPaginaPadrao;

            // Buscar IDs de usuários que têm serviços profissionais cadastrados
            var profissionaisComServicos = await _context.ServicosProfissionais
                .Where(sp => sp.IsAtivo)
                .Select(sp => sp.ProfissionalId)
                .Distinct()
                .ToListAsync();

            // Query base: usuários ativos
            var query = _context.Users
                .Where(u => u.IsActive)
                .Include(u => u.AvaliacoesRecebidas)
                .Include(u => u.ServicosProfissionais.Where(sp => sp.IsAtivo))
                .AsQueryable();

            // Filtrar apenas profissionais (têm categoria OU têm serviços profissionais ativos)
            query = query.Where(u => u.Categoria != null || profissionaisComServicos.Contains(u.Id));

            // LOG PARA DEBUG
            Console.WriteLine($"\n=== NOVA PESQUISA ===");
            Console.WriteLine($"Categoria: '{categoria}'");
            Console.WriteLine($"Termo: '{termo}'");
            Console.WriteLine($"Localização: '{localizacao}'");
            Console.WriteLine($"Preço Min: {precoMin}");
            Console.WriteLine($"Preço Max: {precoMax}");
            Console.WriteLine($"Rating: {ratingFilter}");
            Console.WriteLine($"Premium Only: {premiumOnly}");

            // ============ FILTRO DE CATEGORIA ============
            if (!string.IsNullOrEmpty(categoria))
            {
                var categoriaTrim = categoria.Trim();
                Console.WriteLine($"Aplicando filtro de categoria: '{categoriaTrim}'");

                query = query.Where(u =>
                    (u.Categoria != null && EF.Functions.Like(u.Categoria, $"%{categoriaTrim}%")) ||
                    u.ServicosProfissionais.Any(sp =>
                        sp.Categoria != null && EF.Functions.Like(sp.Categoria, $"%{categoriaTrim}%")
                    )
                );
            }

            // ============ FILTRO DE LOCALIZAÇÃO ============
            if (!string.IsNullOrEmpty(localizacao))
            {
                var localizacaoTrim = localizacao.Trim();
                Console.WriteLine($"Aplicando filtro de localização: '{localizacaoTrim}'");
                query = query.Where(u => u.Localizacao != null &&
                    EF.Functions.Like(u.Localizacao, $"%{localizacaoTrim}%"));
            }

            // ============ FILTRO DE TERMO (BARRA DE PESQUISA) - CORRIGIDO ============
            if (!string.IsNullOrEmpty(termo))
            {
                var termoTrim = termo.Trim();
                Console.WriteLine($"Aplicando filtro de termo: '{termoTrim}'");

                // Buscar ANTES de aplicar o filtro para debug
                var antesDoFiltro = await query.ToListAsync();
                Console.WriteLine($"Profissionais antes do filtro de termo: {antesDoFiltro.Count}");

                // Listar profissionais antes do filtro
                foreach (var p in antesDoFiltro)
                {
                    Console.WriteLine($"- {p.Nome} | Categoria: {p.Categoria} | Serviços: {p.ServicosProfissionais?.Count ?? 0}");
                    if (p.ServicosProfissionais != null)
                    {
                        foreach (var sp in p.ServicosProfissionais)
                        {
                            Console.WriteLine($"  * Serviço: '{sp.Nome}' | Categoria: '{sp.Categoria}'");
                        }
                    }
                }

                // FILTRO DE TERMO CORRIGIDO - Inclui busca em categorias de serviços
                query = query.Where(u =>
                    // Busca no nome do profissional
                    EF.Functions.Like(u.Nome, $"%{termoTrim}%") ||
                    // Busca na especialidade
                    (u.Especialidade != null && EF.Functions.Like(u.Especialidade, $"%{termoTrim}%")) ||
                    // Busca na bio
                    (u.Bio != null && EF.Functions.Like(u.Bio, $"%{termoTrim}%")) ||
                    // Busca na categoria principal
                    (u.Categoria != null && EF.Functions.Like(u.Categoria, $"%{termoTrim}%")) ||
                    // Busca nos serviços profissionais
                    u.ServicosProfissionais.Any(sp =>
                        // Busca no nome do serviço
                        EF.Functions.Like(sp.Nome, $"%{termoTrim}%") ||
                        // Busca na descrição do serviço
                        (sp.Descricao != null && EF.Functions.Like(sp.Descricao, $"%{termoTrim}%")) ||
                        // BUSCA NA CATEGORIA DO SERVIÇO - CRÍTICO PARA "CONSULTORIA"
                        (sp.Categoria != null && EF.Functions.Like(sp.Categoria, $"%{termoTrim}%"))
                    )
                );

                // Log depois do filtro
                var depoisDoFiltro = await query.ToListAsync();
                Console.WriteLine($"Profissionais depois do filtro de termo: {depoisDoFiltro.Count}");
                foreach (var p in depoisDoFiltro)
                {
                    Console.WriteLine($"  ✓ {p.Nome}");
                }
            }

            // ============ FILTRO DE PREÇO ============
            if (precoMin.HasValue && precoMin.Value > 0)
            {
                query = query.Where(u => u.PrecoBase >= precoMin.Value);
            }

            if (precoMax.HasValue && precoMax.Value > 0)
            {
                query = query.Where(u => u.PrecoBase <= precoMax.Value);
            }

            // ============ FILTRO DE PREMIUM ============
            if (premiumOnly == true)
            {
                query = query.Where(u => u.IsPremium);
            }

            // ============ FILTRO DE ESTRELAS ============
            if (ratingFilter.HasValue && ratingFilter.Value >= 1 && ratingFilter.Value <= 5)
            {
                double minRating, maxRating;

                switch (ratingFilter.Value)
                {
                    case 1: minRating = 0.5; maxRating = 1.4; break;
                    case 2: minRating = 1.5; maxRating = 2.4; break;
                    case 3: minRating = 2.5; maxRating = 3.4; break;
                    case 4: minRating = 3.5; maxRating = 4.4; break;
                    case 5: minRating = 4.5; maxRating = 5.0; break;
                    default: minRating = 0; maxRating = 5; break;
                }

                var todosProfissionais = await query.ToListAsync();
                var idsFiltrados = todosProfissionais
                    .Where(u => u.AvaliacoesRecebidas.Any())
                    .Where(u =>
                    {
                        var media = u.AvaliacoesRecebidas.Average(a => a.Nota);
                        return media >= minRating && media <= maxRating;
                    })
                    .Select(u => u.Id)
                    .ToList();

                if (idsFiltrados.Any())
                {
                    query = query.Where(u => idsFiltrados.Contains(u.Id));
                }
                else
                {
                    query = query.Where(u => false);
                }
            }

            // ============ CALCULAR TOTAL DE RESULTADOS ============
            var totalResultados = await query.CountAsync();
            var totalPaginas = (int)Math.Ceiling((double)totalResultados / profissionaisPorPagina);

            // Ajustar página atual
            pagina = Math.Max(1, Math.Min(pagina, totalPaginas > 0 ? totalPaginas : 1));

            // ============ BUSCAR PROFISSIONAIS COM PAGINAÇÃO ============
            var profissionais = await query
                .OrderByDescending(u => u.IsPremium)
                .ThenByDescending(u => u.AvaliacoesRecebidas.Any() ? u.AvaliacoesRecebidas.Average(a => a.Nota) : 0)
                .Skip((pagina - 1) * profissionaisPorPagina)
                .Take(profissionaisPorPagina)
                .ToListAsync();

            // ============ CALCULAR AVALIAÇÃO MÉDIA ============
            foreach (var profissional in profissionais)
            {
                if (profissional.AvaliacoesRecebidas != null && profissional.AvaliacoesRecebidas.Any())
                {
                    profissional.AvaliacaoMedia = Math.Round(profissional.AvaliacoesRecebidas.Average(a => (double)a.Nota), 1);
                    profissional.TotalAvaliacoes = profissional.AvaliacoesRecebidas.Count;
                }
                else
                {
                    profissional.AvaliacaoMedia = 0;
                    profissional.TotalAvaliacoes = 0;
                }
            }

            // LOG FINAL
            Console.WriteLine($"\n=== RESULTADO FINAL ===");
            Console.WriteLine($"Total de profissionais encontrados: {totalResultados}");
            Console.WriteLine($"Página {pagina} de {totalPaginas}");
            foreach (var p in profissionais)
            {
                Console.WriteLine($"- {p.Nome} | Categoria: {p.Categoria} | Premium: {p.IsPremium}");
                if (p.ServicosProfissionais != null && p.ServicosProfissionais.Any())
                {
                    foreach (var sp in p.ServicosProfissionais)
                    {
                        Console.WriteLine($"  * Serviço: {sp.Nome} | Categoria: {sp.Categoria}");
                    }
                }
            }

            // ============ PASSAR DADOS PARA VIEW ============
            ViewBag.Categoria = categoria;
            ViewBag.Localizacao = localizacao;
            ViewBag.Termo = termo;
            ViewBag.PrecoMin = precoMin;
            ViewBag.PrecoMax = precoMax;
            ViewBag.RatingFilter = ratingFilter;
            ViewBag.PremiumOnly = premiumOnly;
            ViewBag.PaginaAtual = pagina;
            ViewBag.TotalPaginas = totalPaginas;
            ViewBag.TotalResultados = totalResultados;
            ViewBag.ProfissionaisPorPagina = profissionaisPorPagina;

            // ============ OBTER CATEGORIAS COMBINADAS ============
            var categoriasUsuario = await _context.Users
                .Where(u => u.Categoria != null && u.IsActive)
                .Select(u => u.Categoria)
                .Where(c => c != null)
                .Distinct()
                .ToListAsync();

            var categoriasServicos = await _context.ServicosProfissionais
                .Where(sp => sp.IsAtivo && sp.Categoria != null)
                .Select(sp => sp.Categoria)
                .Where(c => c != null)
                .Distinct()
                .ToListAsync();

            // Combinar e ordenar
            var todasCategorias = categoriasUsuario
                .Union(categoriasServicos)
                .Where(c => !string.IsNullOrWhiteSpace(c))
                .Distinct()
                .OrderBy(c => c)
                .ToList();

            ViewBag.Categorias = todasCategorias;
            Console.WriteLine($"Categorias disponíveis: {string.Join(", ", todasCategorias)}");

            // ============ CARREGAR ESTATÍSTICAS ============
            await CarregarEstatisticas();

            return View(profissionais);
        }

        // GET: Home/DetalhesProfissional/{id}
        public async Task<IActionResult> DetalhesProfissional(string id)
        {
            var profissional = await _context.Users
                .Include(u => u.AvaliacoesRecebidas)
                    .ThenInclude(a => a.Avaliador)
                .Include(u => u.ServicosProfissionais.Where(sp => sp.IsAtivo))
                    .ThenInclude(sp => sp.ExemplosTrabalhos)
                .Include(u => u.PortfolioItems.Where(pi => pi.IsAtivo))
                .FirstOrDefaultAsync(u => u.Id == id && u.IsActive);

            if (profissional == null)
            {
                return NotFound();
            }

            // Verificar se é profissional
            var isProfissional = profissional.Categoria != null ||
                (profissional.ServicosProfissionais != null && profissional.ServicosProfissionais.Any(sp => sp.IsAtivo));

            if (!isProfissional)
            {
                return NotFound();
            }

            // Verificar se é favorito
            if (User.Identity.IsAuthenticated)
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                ViewBag.IsFavorito = await _context.Favoritos
                    .AnyAsync(f => f.ClienteId == userId && f.ProfissionalId == id);
            }
            else
            {
                ViewBag.IsFavorito = false;
            }

            // Calcular estatísticas
            var servicosConcluidos = await _context.Servicos
                .CountAsync(s => s.ProfissionalId == id && s.Estado == EstadoServico.Concluido);

            var totalAvaliacoes = profissional.AvaliacoesRecebidas?.Count ?? 0;
            var avaliacaoMedia = totalAvaliacoes > 0
                ? Math.Round(profissional.AvaliacoesRecebidas.Average(a => (double)a.Nota), 1)
                : 0;

            ViewBag.DisponivelAgora = new Random().Next(0, 10) > 3;

            var viewModel = new DetalhesProfissionalViewModel
            {
                Profissional = profissional,
                ServicosConcluidos = servicosConcluidos,
                TotalAvaliacoes = totalAvaliacoes,
                AvaliacaoMedia = avaliacaoMedia
            };

            return View(viewModel);
        }

        // GET: Home/GetPortfolioItems/{profissionalId}
        [HttpGet]
        public async Task<IActionResult> GetPortfolioItems(string profissionalId)
        {
            try
            {
                var portfolioItems = await _context.PortfolioItems
                    .Where(p => p.ProfissionalId == profissionalId && p.IsAtivo)
                    .OrderByDescending(p => p.IsFeatured)
                    .ThenByDescending(p => p.DataProjeto ?? p.DataCriacao)
                    .Select(p => new
                    {
                        p.Id,
                        p.Titulo,
                        p.Descricao,
                        p.ImagemUrl,
                        p.LinkProjeto,
                        Tipo = (int)p.Tipo,
                        p.IsFeatured,
                        DataProjeto = p.DataProjeto.HasValue ? p.DataProjeto.Value.ToString("yyyy-MM-dd") : null,
                        DataCriacao = p.DataCriacao.ToString("yyyy-MM-dd"),
                        Visualizacoes = 0
                    })
                    .ToListAsync();

                return Json(portfolioItems);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao carregar portfólio do profissional {ProfissionalId}", profissionalId);
                return Json(new { error = "Erro ao carregar portfólio" });
            }
        }

        // GET: Home/Sobre
        public IActionResult Sobre()
        {
            return View();
        }

        // GET: Home/Contactos
        public IActionResult Contactos()
        {
            return View();
        }

        // POST: Home/Contactos
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Contactos(ContactoViewModel model)
        {
            if (ModelState.IsValid)
            {
                TempData["SuccessMessage"] = "A sua mensagem foi enviada com sucesso. Entraremos em contacto brevemente.";
                return RedirectToAction(nameof(Contactos));
            }
            return View(model);
        }

        // GET: Home/Privacy
        public IActionResult Privacy()
        {
            return View();
        }

        // GET: Home/Error
        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        // Métodos auxiliares
        private async Task<List<ApplicationUser>> GetMelhoresAvaliados()
        {
            var profissionais = await _context.Users
                .Where(u => (u.Categoria != null || _context.ServicosProfissionais.Any(sp => sp.ProfissionalId == u.Id)) && u.IsActive)
                .Include(u => u.AvaliacoesRecebidas)
                .Take(6)
                .ToListAsync();

            foreach (var p in profissionais)
            {
                p.AvaliacaoMedia = p.AvaliacoesRecebidas != null && p.AvaliacoesRecebidas.Any()
                    ? Math.Round(p.AvaliacoesRecebidas.Average(a => (double)a.Nota), 1)
                    : 0;
            }

            return profissionais
                .OrderByDescending(p => p.AvaliacaoMedia)
                .ThenByDescending(p => p.AvaliacoesRecebidas != null ? p.AvaliacoesRecebidas.Count : 0)
                .ToList();
        }

        private async Task<List<Servico>> GetServicosRecentes()
        {
            return await _context.Servicos
                .Include(s => s.Cliente)
                .Include(s => s.Profissional)
                .Where(s => s.Estado == EstadoServico.Concluido)
                .OrderByDescending(s => s.DataConclusaoFinal ?? s.DataSolicitacao)
                .Take(5)
                .ToListAsync();
        }

        private async Task CarregarEstatisticas()
        {
            try
            {
                var avaliacoes = await _context.Avaliacoes
                    .Select(a => (double)a.Nota)
                    .ToListAsync();

                ViewBag.AvaliacaoMediaGeral = avaliacoes.Any() ? Math.Round(avaliacoes.Average(), 1) : 0;

                var precos = await _context.Users
                    .Where(u => u.Categoria != null && u.IsActive && u.PrecoBase.HasValue)
                    .Select(u => (double)u.PrecoBase.Value)
                    .ToListAsync();

                ViewBag.PrecoMedio = precos.Any() ? (decimal)Math.Round(precos.Average(), 2) : 0;
                ViewBag.TotalPremium = await _context.Users
                    .CountAsync(u => u.Categoria != null && u.IsActive && u.IsPremium);

                var profissionaisAtivos = await _context.Users
                    .Where(u => u.Categoria != null && u.IsActive)
                    .Include(u => u.AvaliacoesRecebidas)
                    .ToListAsync();

                ViewBag.RatingDistribution = new Dictionary<string, int>
                {
                    ["5"] = profissionaisAtivos.Count(u => u.AvaliacoesRecebidas.Any() && u.AvaliacoesRecebidas.Average(a => a.Nota) >= 4.5),
                    ["4"] = profissionaisAtivos.Count(u => u.AvaliacoesRecebidas.Any() && u.AvaliacoesRecebidas.Average(a => a.Nota) >= 3.5 && u.AvaliacoesRecebidas.Average(a => a.Nota) < 4.5),
                    ["3"] = profissionaisAtivos.Count(u => u.AvaliacoesRecebidas.Any() && u.AvaliacoesRecebidas.Average(a => a.Nota) >= 2.5 && u.AvaliacoesRecebidas.Average(a => a.Nota) < 3.5),
                    ["2"] = profissionaisAtivos.Count(u => u.AvaliacoesRecebidas.Any() && u.AvaliacoesRecebidas.Average(a => a.Nota) >= 1.5 && u.AvaliacoesRecebidas.Average(a => a.Nota) < 2.5),
                    ["1"] = profissionaisAtivos.Count(u => u.AvaliacoesRecebidas.Any() && u.AvaliacoesRecebidas.Average(a => a.Nota) >= 0.5 && u.AvaliacoesRecebidas.Average(a => a.Nota) < 1.5),
                    ["0"] = profissionaisAtivos.Count(u => !u.AvaliacoesRecebidas.Any())
                };
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Erro ao calcular estatísticas: {ex.Message}");
                ViewBag.AvaliacaoMediaGeral = 0;
                ViewBag.PrecoMedio = 0;
                ViewBag.TotalPremium = 0;
                ViewBag.RatingDistribution = new Dictionary<string, int>
                {
                    ["5"] = 0,
                    ["4"] = 0,
                    ["3"] = 0,
                    ["2"] = 0,
                    ["1"] = 0,
                    ["0"] = 0
                };
            }
        }
    }

    // ViewModels
    public class HomeViewModel
    {
        public int TotalServicos { get; set; }
        public int TotalProfissionais { get; set; }
        public List<ApplicationUser> MelhoresAvaliados { get; set; }
        public List<Servico> ServicosRecentes { get; set; }
    }

    public class DetalhesProfissionalViewModel
    {
        public ApplicationUser Profissional { get; set; }
        public int ServicosConcluidos { get; set; }
        public int TotalAvaliacoes { get; set; }
        public double AvaliacaoMedia { get; set; }
    }

    public class ContactoViewModel
    {
        [Required(ErrorMessage = "O nome é obrigatório")]
        [StringLength(100, ErrorMessage = "O nome não pode ter mais de 100 caracteres")]
        [Display(Name = "Nome")]
        public string Nome { get; set; }

        [Required(ErrorMessage = "O email é obrigatório")]
        [EmailAddress(ErrorMessage = "Email inválido")]
        [Display(Name = "Email")]
        public string Email { get; set; }

        [Required(ErrorMessage = "O assunto é obrigatório")]
        [StringLength(200, ErrorMessage = "O assunto não pode ter mais de 200 caracteres")]
        [Display(Name = "Assunto")]
        public string Assunto { get; set; }

        [Required(ErrorMessage = "A mensagem é obrigatória")]
        [StringLength(5000, ErrorMessage = "A mensagem não pode ter mais de 5000 caracteres")]
        [Display(Name = "Mensagem")]
        public string Mensagem { get; set; }
    }
}