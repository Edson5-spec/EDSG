using EDSG.Data;
using EDSG.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Linq;

namespace EDSG.Controllers {
    [Authorize]
    public class DashboardController : Controller {
        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<DashboardController> _logger;

        public DashboardController(AppDbContext context, IHttpContextAccessor httpContextAccessor, ILogger<DashboardController> logger) {
            _context = context;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }

        // =============== DASHBOARD PRINCIPAL ===============

        public async Task<IActionResult> Index() {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var modo = HttpContext.Session.GetString("DashboardMode") ?? "Cliente";
            var viewModel = new DashboardViewModel {
                Modo = modo == "Profissional" ? ModoDashboard.Profissional : ModoDashboard.Cliente
            };

            if (viewModel.Modo == ModoDashboard.Cliente) {
                await CarregarDadosCliente(userId, viewModel);
            } else {
                await CarregarDadosProfissional(userId, viewModel);
            }

            if (viewModel.Modo == ModoDashboard.Profissional) {
                viewModel.ServicosProfissionais = await _context.ServicosProfissionais
                    .Where(s => s.ProfissionalId == userId)
                    .OrderByDescending(s => s.DataCriacao)
                    .Take(5)
                    .ToListAsync();
            }

            return View(viewModel);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult SwitchMode(string mode) {
            if (string.IsNullOrEmpty(mode)) {
                mode = "Cliente";
            }
            HttpContext.Session.SetString("DashboardMode", mode);
            return RedirectToAction(nameof(Index));
        }

        // =============== MENSAGENS ===============

        public async Task<IActionResult> Mensagens(string? id = null, bool favoritos = false) {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(userId))
                return Challenge();

            var favoritosIds = await _context.Favoritos
                .Where(f => f.ClienteId == userId)
                .Select(f => f.ProfissionalId)
                .ToListAsync();

            var mensagens = await _context.Mensagens
                .Where(m => (m.RemetenteId == userId || m.DestinatarioId == userId) &&
                           (m.RemetenteId == userId ? !m.DeletedForSender : !m.DeletedForReceiver))
                .Include(m => m.Remetente)
                .Include(m => m.Destinatario)
                .OrderByDescending(m => m.DataEnvio)
                .ToListAsync();

            var conversas = mensagens
                .GroupBy(m => m.RemetenteId == userId ? m.DestinatarioId : m.RemetenteId)
                .Select(g => new ConversaResumo {
                    OutroUsuarioId = g.Key,
                    OutroUsuario = g.First().RemetenteId == userId
                        ? g.First().Destinatario
                        : g.First().Remetente,
                    UltimaMensagem = g.OrderByDescending(m => m.DataEnvio).First(),
                    MensagensNaoLidas = g.Count(m => !m.IsLida && m.DestinatarioId == userId),
                    IsFavorito = favoritosIds.Contains(g.Key)
                })
                .OrderByDescending(g => g.UltimaMensagem.DataEnvio)
                .ToList();

            List<Mensagem>? mensagensConversa = null;
            ApplicationUser? destinatarioInfo = null;

            if (!string.IsNullOrEmpty(id)) {
                destinatarioInfo = await _context.Users.FindAsync(id);

                if (destinatarioInfo != null) {
                    mensagensConversa = await _context.Mensagens
                        .Where(m => (m.RemetenteId == userId && m.DestinatarioId == id && !m.DeletedForSender) ||
                                   (m.RemetenteId == id && m.DestinatarioId == userId && !m.DeletedForReceiver))
                        .Include(m => m.Remetente)
                        .Include(m => m.Destinatario)
                        .OrderBy(m => m.DataEnvio)
                        .ToListAsync();

                    var mensagensNaoLidas = mensagensConversa
                        .Where(m => m.DestinatarioId == userId && !m.IsLida)
                        .ToList();

                    foreach (var mensagem in mensagensNaoLidas) {
                        mensagem.IsLida = true;
                    }

                    if (mensagensNaoLidas.Any()) {
                        await _context.SaveChangesAsync();
                    }
                }
            }

            var viewModelMensagens = new MensagensViewModel {
                Conversas = conversas,
                MensagensConversa = mensagensConversa,
                ConversaAtualId = id,
                UsuarioId = userId,
                MostrarApenasFavoritos = favoritos
            };

            return View(viewModelMensagens);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EnviarMensagem([FromForm] string destinatarioId, [FromForm] string texto) {
            try {
                if (string.IsNullOrEmpty(destinatarioId)) {
                    return Json(new { success = false, message = "Destinatário não especificado." });
                }

                if (string.IsNullOrEmpty(texto?.Trim())) {
                    return Json(new { success = false, message = "A mensagem não pode estar vazia." });
                }

                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId)) {
                    return Json(new { success = false, message = "Usuário não autenticado." });
                }

                var destinatario = await _context.Users.FindAsync(destinatarioId);
                if (destinatario == null) {
                    return Json(new { success = false, message = "Destinatário não encontrado." });
                }

                var mensagem = new Mensagem {
                    RemetenteId = userId,
                    DestinatarioId = destinatarioId,
                    Texto = texto.Trim(),
                    DataEnvio = DateTime.UtcNow,
                    IsLida = false,
                    DeletedForSender = false,
                    DeletedForReceiver = false
                };

                _context.Mensagens.Add(mensagem);
                await _context.SaveChangesAsync();

                var remetente = await _context.Users.FindAsync(userId);

                return Json(new {
                    success = true,
                    id = mensagem.Id,
                    texto = mensagem.Texto,
                    dataEnvio = mensagem.DataEnvio.ToLocalTime().ToString("HH:mm"),
                    dataCompleta = mensagem.DataEnvio.ToLocalTime().ToString("dd/MM/yyyy HH:mm:ss"),
                    remetenteId = mensagem.RemetenteId,
                    remetenteNome = remetente?.Nome ?? "Você",
                    isLida = mensagem.IsLida
                });
            } catch (Exception ex) {
                _logger.LogError(ex, "Erro ao enviar mensagem");
                return Json(new { success = false, message = "Erro ao enviar mensagem: " + ex.Message });
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ApagarConversa(string destinatarioId) {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var mensagens = await _context.Mensagens
                .Where(m => (m.RemetenteId == userId && m.DestinatarioId == destinatarioId) ||
                           (m.RemetenteId == destinatarioId && m.DestinatarioId == userId))
                .ToListAsync();

            if (!mensagens.Any()) {
                TempData["ErrorMessage"] = "Conversa não encontrada.";
                return RedirectToAction(nameof(Mensagens));
            }

            foreach (var mensagem in mensagens) {
                if (mensagem.RemetenteId == userId) {
                    mensagem.DeletedForSender = true;
                } else if (mensagem.DestinatarioId == userId) {
                    mensagem.DeletedForReceiver = true;
                }

                if (mensagem.DeletedForSender && mensagem.DeletedForReceiver) {
                    _context.Mensagens.Remove(mensagem);
                }
            }

            await _context.SaveChangesAsync();
            TempData["SuccessMessage"] = "Conversa apagada com sucesso!";
            return RedirectToAction(nameof(Mensagens));
        }

        public async Task<IActionResult> GetMensagensConversa(string id) {
            if (string.IsNullOrEmpty(id))
                return BadRequest();

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var mensagens = await _context.Mensagens
                .Where(m => (m.RemetenteId == userId && m.DestinatarioId == id && !m.DeletedForSender) ||
                           (m.RemetenteId == id && m.DestinatarioId == userId && !m.DeletedForReceiver))
                .Include(m => m.Remetente)
                .Include(m => m.Destinatario)
                .OrderBy(m => m.DataEnvio)
                .ToListAsync();

            var mensagensNaoLidas = mensagens
                .Where(m => m.DestinatarioId == userId && !m.IsLida)
                .ToList();

            foreach (var msg in mensagensNaoLidas) {
                msg.IsLida = true;
            }

            if (mensagensNaoLidas.Any()) {
                await _context.SaveChangesAsync();
            }

            ViewBag.UsuarioId = userId;
            return PartialView("_MensagensPartial", mensagens);
        }

        public async Task<IActionResult> GetConversas() {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var favoritosIds = await _context.Favoritos
                .Where(f => f.ClienteId == userId)
                .Select(f => f.ProfissionalId)
                .ToListAsync();

            var mensagens = await _context.Mensagens
                .Where(m => (m.RemetenteId == userId || m.DestinatarioId == userId) &&
                           (m.RemetenteId == userId ? !m.DeletedForSender : !m.DeletedForReceiver))
                .Include(m => m.Remetente)
                .Include(m => m.Destinatario)
                .OrderByDescending(m => m.DataEnvio)
                .ToListAsync();

            var conversas = mensagens
                .GroupBy(m => m.RemetenteId == userId ? m.DestinatarioId : m.RemetenteId)
                .Select(g => new ConversaResumo {
                    OutroUsuarioId = g.Key,
                    OutroUsuario = g.First().RemetenteId == userId
                        ? g.First().Destinatario
                        : g.First().Remetente,
                    UltimaMensagem = g.OrderByDescending(m => m.DataEnvio).First(),
                    MensagensNaoLidas = g.Count(m => !m.IsLida && m.DestinatarioId == userId),
                    IsFavorito = favoritosIds.Contains(g.Key)
                })
                .OrderByDescending(g => g.UltimaMensagem.DataEnvio)
                .ToList();

            ViewBag.UsuarioId = userId;
            return PartialView("_ConversasPartial", conversas);
        }

        public async Task<IActionResult> NovaConversa(bool favoritos = false) {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var todosUsuarios = await _context.Users
                .Where(u => u.Id != userId && u.IsActive)
                .OrderBy(u => u.Nome)
                .ToListAsync();

            var favoritosIds = await _context.Favoritos
                .Where(f => f.ClienteId == userId)
                .Select(f => f.ProfissionalId)
                .ToListAsync();

            var viewModel = new MensagensViewModel {
                UsuarioId = userId,
                MostrarApenasFavoritos = favoritos,
                UsuariosFavoritos = todosUsuarios.Where(u => favoritosIds.Contains(u.Id)).ToList(),
                OutrosUsuarios = todosUsuarios.Where(u => !favoritosIds.Contains(u.Id)).ToList()
            };

            ViewBag.UsuarioId = userId;
            return View(viewModel);
        }

        [HttpPost]
        public async Task<IActionResult> MarcarComoLidas(string remetenteId) {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var mensagensNaoLidas = await _context.Mensagens
                .Where(m => m.RemetenteId == remetenteId && m.DestinatarioId == userId && !m.IsLida)
                .ToListAsync();

            foreach (var msg in mensagensNaoLidas) {
                msg.IsLida = true;
            }

            await _context.SaveChangesAsync();
            return Json(new { success = true, count = mensagensNaoLidas.Count });
        }

        [HttpGet]
        public async Task<IActionResult> GetUnreadCount() {
            if (!User.Identity.IsAuthenticated) {
                return Json(new { count = 0 });
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var unreadCount = await _context.Mensagens
                .CountAsync(m => m.DestinatarioId == userId && !m.IsLida && !m.DeletedForReceiver);

            return Json(new { count = unreadCount });
        }

        // =============== ACTIONS AJAX ===============

        [HttpGet]
        public async Task<IActionResult> GetEstatisticasAjax() {
            try {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var modo = HttpContext.Session.GetString("DashboardMode") ?? "Cliente";

                if (modo != "Profissional" || string.IsNullOrEmpty(userId)) {
                    return Json(new { });
                }

                var totalServicos = await _context.Servicos
                    .CountAsync(s => s.ProfissionalId == userId);

                var servicosConcluidos = await _context.Servicos
                    .CountAsync(s => s.ProfissionalId == userId && s.Estado == EstadoServico.Concluido);

                var servicosPendentes = await _context.Servicos
                    .CountAsync(s => s.ProfissionalId == userId && s.Estado == EstadoServico.Pendente);

                var avaliacaoMedia = await _context.Avaliacoes
                    .Where(a => a.AvaliadoId == userId)
                    .Select(a => (double?)a.Nota)
                    .DefaultIfEmpty()
                    .AverageAsync() ?? 0;

                var receitaTotal = (await _context.Servicos
                    .Where(s => s.ProfissionalId == userId && s.Estado == EstadoServico.Concluido)
                    .SumAsync(s => (double?)s.PrecoAcordado)) ?? 0;

                return Json(new {
                    totalServicos = totalServicos,
                    servicosConcluidos = servicosConcluidos,
                    servicosPendentes = servicosPendentes,
                    avaliacaoMedia = avaliacaoMedia.ToString("F1"),
                    receitaTotal = receitaTotal.ToString("F0")
                });
            } catch (Exception ex) {
                _logger.LogError(ex, "Erro ao buscar estatísticas AJAX");
                return Json(new { error = true });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetSolicitacoesAjax() {
            try {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var modo = HttpContext.Session.GetString("DashboardMode") ?? "Cliente";

                if (modo != "Profissional" || string.IsNullOrEmpty(userId)) {
                    return PartialView("_SolicitacoesPartial", new List<Servico>());
                }

                var solicitacoes = await _context.Servicos
                    .Include(s => s.Cliente)
                    .Where(s => s.ProfissionalId == userId && s.Estado == EstadoServico.Pendente)
                    .OrderByDescending(s => s.DataSolicitacao)
                    .Take(5)
                    .ToListAsync();

                return PartialView("_SolicitacoesPartial", solicitacoes);
            } catch (Exception ex) {
                _logger.LogError(ex, "Erro ao buscar solicitações AJAX");
                return PartialView("_SolicitacoesPartial", new List<Servico>());
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetServicosAjax(string? estado, string? ordenar) {
            try {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var modo = HttpContext.Session.GetString("DashboardMode") ?? "Cliente";
                var isProfissional = modo == "Profissional";

                IQueryable<Servico> query;

                if (isProfissional) {
                    query = _context.Servicos
                        .Include(s => s.Cliente)
                        .Include(s => s.Profissional)
                        .Where(s => s.ProfissionalId == userId);
                } else {
                    query = _context.Servicos
                        .Include(s => s.Cliente)
                        .Include(s => s.Profissional)
                        .Where(s => s.ClienteId == userId);
                }

                if (!string.IsNullOrEmpty(estado) && Enum.TryParse<EstadoServico>(estado, out var estadoEnum)) {
                    query = query.Where(s => s.Estado == estadoEnum);
                }

                query = ordenar switch {
                    "dataAsc" => query.OrderBy(s => s.DataSolicitacao),
                    "precoDesc" => query.OrderByDescending(s => s.PrecoAcordado),
                    "precoAsc" => query.OrderBy(s => s.PrecoAcordado),
                    "titulo" => query.OrderBy(s => s.Titulo),
                    _ => query.OrderByDescending(s => s.DataSolicitacao)
                };

                var servicos = await query.ToListAsync();

                ViewBag.Modo = modo;
                ViewBag.IsProfissional = isProfissional;

                return PartialView("_ServicosTablePartial", servicos);
            } catch (Exception ex) {
                _logger.LogError(ex, "Erro ao buscar serviços AJAX");
                return Content("<tr><td colspan='6' class='text-center py-5 text-danger'>Erro ao carregar serviços</td></tr>");
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetDetalhesServicoAjax(int id) {
            try {
                var servico = await _context.Servicos
                    .Include(s => s.Cliente)
                    .Include(s => s.Profissional)
                    .Include(s => s.Avaliacao)
                    .FirstOrDefaultAsync(s => s.Id == id);

                if (servico == null) {
                    return NotFound();
                }

                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var isCliente = servico.ClienteId == userId;
                var isProfissional = servico.ProfissionalId == userId;

                if (!isCliente && !isProfissional && !User.IsInRole("Admin")) {
                    return Forbid();
                }

                var mensagensRecentes = await _context.Mensagens
                    .Where(m => (m.RemetenteId == servico.ClienteId && m.DestinatarioId == servico.ProfissionalId) ||
                               (m.RemetenteId == servico.ProfissionalId && m.DestinatarioId == servico.ClienteId))
                    .OrderByDescending(m => m.DataEnvio)
                    .Take(20)
                    .ToListAsync();

                var viewModel = new DetalhesServicoViewModel {
                    Servico = servico,
                    IsCliente = isCliente,
                    IsProfissional = isProfissional,
                    MensagensRecentes = mensagensRecentes,
                    PodeAceitar = isProfissional && servico.Estado == EstadoServico.Pendente,
                    PodeRecusar = isProfissional && servico.Estado == EstadoServico.Pendente,
                    PodeIniciar = isProfissional && servico.Estado == EstadoServico.Aceite,
                    PodeConcluir = isProfissional && servico.Estado == EstadoServico.EmProgresso,
                    PodeConfirmarConclusao = isCliente && servico.Estado == EstadoServico.AguardandoConfirmacao,
                    PodeCancelar = servico.PodeCancelar && (isCliente || isProfissional),
                    PodeAvaliar = isCliente && servico.Estado == EstadoServico.Concluido && servico.NotaCliente == null,
                    PodeResponderAvaliacao = isProfissional && servico.Estado == EstadoServico.Concluido &&
                                             servico.NotaCliente != null && string.IsNullOrEmpty(servico.RespostaProfissional)
                };

                return PartialView("_DetalhesServicoPartial", viewModel);
            } catch (Exception ex) {
                _logger.LogError(ex, "Erro ao buscar detalhes AJAX");
                return StatusCode(500);
            }
        }

        // =============== SERVIÇOS ===============

        public async Task<IActionResult> Servicos() {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var modo = HttpContext.Session.GetString("DashboardMode") ?? "Cliente";
            var isProfissional = modo == "Profissional";

            List<Servico> servicos;

            if (isProfissional) {
                servicos = await _context.Servicos
                    .Include(s => s.Cliente)
                    .Include(s => s.Profissional)
                    .Where(s => s.ProfissionalId == userId)
                    .OrderByDescending(s => s.DataSolicitacao)
                    .ToListAsync();
            } else {
                servicos = await _context.Servicos
                    .Include(s => s.Cliente)
                    .Include(s => s.Profissional)
                    .Where(s => s.ClienteId == userId)
                    .OrderByDescending(s => s.DataSolicitacao)
                    .ToListAsync();
            }

            ViewBag.Modo = modo;
            ViewBag.IsProfissional = isProfissional;
            return View(servicos);
        }

        public async Task<IActionResult> NovoServico(string profissionalId) {
            var profissional = await _context.Users.FindAsync(profissionalId);
            if (profissional == null) {
                return NotFound();
            }

            var model = new NovoServicoViewModel {
                ProfissionalId = profissionalId,
                ProfissionalNome = profissional.Nome,
                ProfissionalCategoria = profissional.Categoria ?? "Profissional",
                PrecoSugerido = profissional.PrecoBase ?? 0
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> NovoServico(NovoServicoViewModel model) {
            if (ModelState.IsValid) {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                var servico = new Servico {
                    ClienteId = userId,
                    ProfissionalId = model.ProfissionalId,
                    Titulo = model.Titulo,
                    Descricao = model.Descricao,
                    Categoria = model.Categoria,
                    Localizacao = model.Localizacao,
                    PrecoAcordado = model.Preco,
                    Estado = EstadoServico.Pendente,
                    DataSolicitacao = DateTime.UtcNow,
                    UltimaAtualizacao = DateTime.UtcNow
                };

                _context.Servicos.Add(servico);
                await _context.SaveChangesAsync();

                var mensagem = new Mensagem {
                    RemetenteId = userId,
                    DestinatarioId = model.ProfissionalId,
                    Texto = $"[SISTEMA] Olá! Acabei de solicitar um serviço: '{model.Titulo}'. Por favor, verifique no seu dashboard.",
                    DataEnvio = DateTime.UtcNow,
                    IsLida = false
                };
                _context.Mensagens.Add(mensagem);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Pedido de serviço enviado com sucesso! O profissional será notificado.";
                return RedirectToAction(nameof(Servicos));
            }

            if (!string.IsNullOrEmpty(model.ProfissionalId)) {
                var profissional = await _context.Users.FindAsync(model.ProfissionalId);
                if (profissional != null) {
                    model.ProfissionalNome = profissional.Nome;
                    model.ProfissionalCategoria = profissional.Categoria ?? "Profissional";
                }
            }

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> EditarServico(int id) {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var servico = await _context.Servicos
                .Include(s => s.Cliente)
                .Include(s => s.Profissional)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (servico == null) {
                return NotFound();
            }

            if (servico.ClienteId != userId || servico.Estado != EstadoServico.Pendente) {
                return Forbid();
            }

            var model = new EditarServicoViewModel {
                Id = servico.Id,
                Titulo = servico.Titulo,
                Descricao = servico.Descricao,
                Categoria = servico.Categoria,
                Localizacao = servico.Localizacao,
                PrecoAcordado = servico.PrecoAcordado
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditarServico(int id, EditarServicoViewModel model) {
            if (id != model.Id) {
                return NotFound();
            }

            if (ModelState.IsValid) {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var servico = await _context.Servicos.FindAsync(id);

                if (servico == null) {
                    return NotFound();
                }

                if (servico.ClienteId != userId || servico.Estado != EstadoServico.Pendente) {
                    return Forbid();
                }

                servico.Titulo = model.Titulo;
                servico.Descricao = model.Descricao;
                servico.Categoria = model.Categoria;
                servico.Localizacao = model.Localizacao;
                servico.PrecoAcordado = model.PrecoAcordado;
                servico.UltimaAtualizacao = DateTime.UtcNow;

                _context.Servicos.Update(servico);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Serviço atualizado com sucesso!";
                return RedirectToAction(nameof(DetalhesServico), new { id = servico.Id });
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResponderServico(ResponderServicoViewModel model) {
            var servico = await _context.Servicos
                .Include(s => s.Cliente)
                .Include(s => s.Profissional)
                .FirstOrDefaultAsync(s => s.Id == model.ServicoId);

            if (servico == null) {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isProfissional = servico.ProfissionalId == userId;

            if (!isProfissional) {
                return Forbid();
            }

            switch (model.Acao.ToLower()) {
                case "aceitar":
                if (servico.Estado == EstadoServico.Pendente) {
                    servico.Estado = EstadoServico.Aceite;
                    servico.DataAceitacao = DateTime.UtcNow;
                    servico.ObservacoesProfissional = model.Observacoes;
                    servico.UltimaAtualizacao = DateTime.UtcNow;

                    TempData["SuccessMessage"] = "Serviço aceite com sucesso!";

                    await EnviarMensagemSistema(
                        servico.ProfissionalId,
                        servico.ClienteId,
                        $"O profissional {servico.Profissional.Nome} ACEITOU seu serviço: '{servico.Titulo}'."
                    );
                }
                break;

                case "recusar":
                if (servico.Estado == EstadoServico.Pendente) {
                    servico.Estado = EstadoServico.Recusado;
                    servico.Motivo = model.Motivo;
                    servico.UltimaAtualizacao = DateTime.UtcNow;

                    TempData["InfoMessage"] = "Serviço recusado.";

                    await EnviarMensagemSistema(
                        servico.ProfissionalId,
                        servico.ClienteId,
                        $"O profissional {servico.Profissional.Nome} RECUSOU seu serviço: '{servico.Titulo}'. Motivo: {model.Motivo ?? "Não especificado"}"
                    );
                }
                break;

                case "iniciar":
                if (servico.Estado == EstadoServico.Aceite) {
                    servico.Estado = EstadoServico.EmProgresso;
                    servico.DataInicio = DateTime.UtcNow;
                    servico.UltimaAtualizacao = DateTime.UtcNow;

                    TempData["SuccessMessage"] = "Serviço iniciado!";

                    await EnviarMensagemSistema(
                        servico.ProfissionalId,
                        servico.ClienteId,
                        $"O profissional {servico.Profissional.Nome} INICIOU o serviço: '{servico.Titulo}'."
                    );
                }
                break;

                case "concluir":
                if (servico.Estado == EstadoServico.EmProgresso) {
                    servico.Estado = EstadoServico.AguardandoConfirmacao;
                    servico.DataConclusaoProfissional = DateTime.UtcNow;
                    servico.ObservacoesProfissional = model.Observacoes;
                    servico.UltimaAtualizacao = DateTime.UtcNow;

                    TempData["SuccessMessage"] = "Serviço marcado como concluído! Aguardando confirmação.";

                    await EnviarMensagemSistema(
                        servico.ProfissionalId,
                        servico.ClienteId,
                        $"O profissional {servico.Profissional.Nome} CONCLUIU o serviço: '{servico.Titulo}'. Por favor, confirme."
                    );
                }
                break;
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(DetalhesServico), new { id = servico.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ConfirmarConclusao(ConfirmarConclusaoViewModel model) {
            var servico = await _context.Servicos
                .Include(s => s.Cliente)
                .Include(s => s.Profissional)
                .FirstOrDefaultAsync(s => s.Id == model.ServicoId);

            if (servico == null) {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isCliente = servico.ClienteId == userId;

            if (!isCliente) {
                return Forbid();
            }

            if (servico.Estado != EstadoServico.AguardandoConfirmacao) {
                TempData["ErrorMessage"] = "Este serviço não está aguardando confirmação.";
                return RedirectToAction(nameof(DetalhesServico), new { id = servico.Id });
            }

            if (model.Confirmado) {
                servico.Estado = EstadoServico.Concluido;
                servico.DataConfirmacaoCliente = DateTime.UtcNow;
                servico.DataConclusaoFinal = DateTime.UtcNow;
                servico.ObservacoesCliente = model.Observacoes;
                servico.UltimaAtualizacao = DateTime.UtcNow;

                TempData["SuccessMessage"] = "Serviço confirmado como concluído!";

                await EnviarMensagemSistema(
                    servico.ClienteId,
                    servico.ProfissionalId,
                    $"O cliente {servico.Cliente.Nome} CONFIRMOU a conclusão do serviço: '{servico.Titulo}'."
                );
            } else {
                servico.Estado = EstadoServico.EmProgresso;
                servico.ObservacoesCliente = model.Observacoes;
                servico.UltimaAtualizacao = DateTime.UtcNow;

                TempData["InfoMessage"] = "Conclusão não confirmada. O profissional será notificado.";

                await EnviarMensagemSistema(
                    servico.ClienteId,
                    servico.ProfissionalId,
                    $"O cliente {servico.Cliente.Nome} NÃO CONFIRMOU a conclusão do serviço: '{servico.Titulo}'. Comentário: {model.Observacoes ?? "Sem comentários"}"
                );
            }

            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(DetalhesServico), new { id = servico.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelarServico(CancelarServicoViewModel model) {
            var servico = await _context.Servicos
                .Include(s => s.Cliente)
                .Include(s => s.Profissional)
                .FirstOrDefaultAsync(s => s.Id == model.ServicoId);

            if (servico == null) {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isCliente = servico.ClienteId == userId;
            var isProfissional = servico.ProfissionalId == userId;

            if (!isCliente && !isProfissional) {
                return Forbid();
            }

            if (!servico.PodeCancelar) {
                TempData["ErrorMessage"] = "Este serviço não pode ser cancelado no estado atual.";
                return RedirectToAction(nameof(DetalhesServico), new { id = servico.Id });
            }

            servico.Estado = EstadoServico.Cancelado;
            servico.Motivo = model.Motivo;
            servico.DataCancelamento = DateTime.UtcNow;
            servico.UltimaAtualizacao = DateTime.UtcNow;

            if (isCliente) {
                await EnviarMensagemSistema(
                    servico.ClienteId,
                    servico.ProfissionalId,
                    $"O cliente {servico.Cliente.Nome} CANCELOU o serviço: '{servico.Titulo}'. Motivo: {model.Motivo}"
                );
            } else {
                await EnviarMensagemSistema(
                    servico.ProfissionalId,
                    servico.ClienteId,
                    $"O profissional {servico.Profissional.Nome} CANCELOU o serviço: '{servico.Titulo}'. Motivo: {model.Motivo}"
                );
            }

            await _context.SaveChangesAsync();
            TempData["InfoMessage"] = "Serviço cancelado com sucesso.";
            return RedirectToAction(nameof(Servicos));
        }

        public async Task<IActionResult> DetalhesServico(int id) {
            var servico = await _context.Servicos
                .Include(s => s.Cliente)
                .Include(s => s.Profissional)
                .Include(s => s.Avaliacao)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (servico == null) {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var isCliente = servico.ClienteId == userId;
            var isProfissional = servico.ProfissionalId == userId;

            if (!isCliente && !isProfissional && !User.IsInRole("Admin")) {
                return Forbid();
            }

            var mensagensRecentes = await _context.Mensagens
                .Where(m => (m.RemetenteId == servico.ClienteId && m.DestinatarioId == servico.ProfissionalId) ||
                           (m.RemetenteId == servico.ProfissionalId && m.DestinatarioId == servico.ClienteId))
                .OrderByDescending(m => m.DataEnvio)
                .Take(20)
                .ToListAsync();

            var viewModel = new DetalhesServicoViewModel {
                Servico = servico,
                IsCliente = isCliente,
                IsProfissional = isProfissional,
                MensagensRecentes = mensagensRecentes,
                PodeAceitar = isProfissional && servico.Estado == EstadoServico.Pendente,
                PodeRecusar = isProfissional && servico.Estado == EstadoServico.Pendente,
                PodeIniciar = isProfissional && servico.Estado == EstadoServico.Aceite,
                PodeConcluir = isProfissional && servico.Estado == EstadoServico.EmProgresso,
                PodeConfirmarConclusao = isCliente && servico.Estado == EstadoServico.AguardandoConfirmacao,
                PodeCancelar = servico.PodeCancelar && (isCliente || isProfissional),
                PodeAvaliar = isCliente && servico.Estado == EstadoServico.Concluido && servico.NotaCliente == null,
                PodeResponderAvaliacao = isProfissional && servico.Estado == EstadoServico.Concluido &&
                                         servico.NotaCliente != null && string.IsNullOrEmpty(servico.RespostaProfissional)
            };

            return View(viewModel);
        }

        public async Task<IActionResult> AvaliarServico(int id) {
            var servico = await _context.Servicos
                .Include(s => s.Profissional)
                .FirstOrDefaultAsync(s => s.Id == id);

            if (servico == null || servico.Estado != EstadoServico.Concluido) {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (servico.ClienteId != userId) {
                return Forbid();
            }

            var model = new AvaliarServicoViewModel {
                ServicoId = id,
                ProfissionalNome = servico.Profissional.Nome,
                Nota = servico.NotaCliente ?? 0,
                Comentario = servico.ComentarioCliente
            };

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AvaliarServico(AvaliarServicoViewModel model) {
            if (ModelState.IsValid) {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var servico = await _context.Servicos
                    .Include(s => s.Cliente)
                    .Include(s => s.Profissional)
                    .FirstOrDefaultAsync(s => s.Id == model.ServicoId);

                if (servico == null || servico.ClienteId != userId) {
                    return Forbid();
                }

                servico.NotaCliente = model.Nota;
                servico.ComentarioCliente = model.Comentario;
                servico.DataAvaliacao = DateTime.UtcNow;
                servico.UltimaAtualizacao = DateTime.UtcNow;

                var avaliacao = new Avaliacao {
                    ServicoId = model.ServicoId,
                    AvaliadorId = userId,
                    AvaliadoId = servico.ProfissionalId,
                    Nota = model.Nota,
                    Comentario = model.Comentario,
                    DataAvaliacao = DateTime.UtcNow
                };

                _context.Avaliacoes.Add(avaliacao);
                await _context.SaveChangesAsync();

                await EnviarMensagemSistema(
                    servico.ClienteId,
                    servico.ProfissionalId,
                    $"O cliente {servico.Cliente.Nome} avaliou o serviço '{servico.Titulo}' com {model.Nota} estrelas!"
                );

                TempData["SuccessMessage"] = "Avaliação enviada com sucesso!";
                return RedirectToAction(nameof(DetalhesServico), new { id = servico.Id });
            }

            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResponderAvaliacao(int servicoId, string resposta) {
            var servico = await _context.Servicos
                .Include(s => s.Cliente)
                .Include(s => s.Profissional)
                .FirstOrDefaultAsync(s => s.Id == servicoId);

            if (servico == null || servico.Estado != EstadoServico.Concluido) {
                return NotFound();
            }

            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (servico.ProfissionalId != userId) {
                return Forbid();
            }

            if (string.IsNullOrWhiteSpace(resposta)) {
                TempData["ErrorMessage"] = "A resposta não pode estar vazia.";
                return RedirectToAction(nameof(DetalhesServico), new { id = servicoId });
            }

            servico.RespostaProfissional = resposta;
            servico.DataResposta = DateTime.UtcNow;
            servico.UltimaAtualizacao = DateTime.UtcNow;

            var avaliacao = await _context.Avaliacoes
                .FirstOrDefaultAsync(a => a.ServicoId == servicoId);

            if (avaliacao != null) {
                avaliacao.Resposta = resposta;
                avaliacao.DataResposta = DateTime.UtcNow;
            }

            await _context.SaveChangesAsync();

            await EnviarMensagemSistema(
                servico.ProfissionalId,
                servico.ClienteId,
                $"O profissional {servico.Profissional.Nome} respondeu à sua avaliação sobre o serviço '{servico.Titulo}'."
            );

            TempData["SuccessMessage"] = "Resposta enviada com sucesso!";
            return RedirectToAction(nameof(DetalhesServico), new { id = servicoId });
        }

        // =============== FAVORITOS ===============

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdicionarFavoritoAjax(string profissionalId) {
            try {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId)) {
                    return Json(new { success = false, message = "Usuário não autenticado." });
                }

                var favoritoExistente = await _context.Favoritos
                    .FirstOrDefaultAsync(f => f.ClienteId == userId && f.ProfissionalId == profissionalId);

                if (favoritoExistente == null) {
                    var favorito = new Favorito {
                        ClienteId = userId,
                        ProfissionalId = profissionalId,
                        DataAdicao = DateTime.UtcNow
                    };

                    _context.Favoritos.Add(favorito);
                    await _context.SaveChangesAsync();

                    return Json(new { success = true, action = "added", message = "Adicionado aos favoritos!" });
                } else {
                    _context.Favoritos.Remove(favoritoExistente);
                    await _context.SaveChangesAsync();

                    return Json(new { success = true, action = "removed", message = "Removido dos favoritos!" });
                }
            } catch (Exception ex) {
                return Json(new { success = false, message = "Erro ao processar favorito: " + ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> VerificarFavorito(string profissionalId) {
            try {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(userId)) {
                    return Json(new { isFavorito = false });
                }

                var isFavorito = await _context.Favoritos
                    .AnyAsync(f => f.ClienteId == userId && f.ProfissionalId == profissionalId);

                return Json(new { isFavorito });
            } catch {
                return Json(new { isFavorito = false });
            }
        }

        public async Task<IActionResult> Favoritos() {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var favoritos = await _context.Favoritos
                .Where(f => f.ClienteId == userId)
                .Include(f => f.Profissional)
                .ToListAsync();

            var profissionais = favoritos.Select(f => f.Profissional).ToList();

            foreach (var profissional in profissionais) {
                profissional.AvaliacoesRecebidas = await _context.Avaliacoes
                    .Where(a => a.AvaliadoId == profissional.Id)
                    .ToListAsync();

                if (profissional.AvaliacoesRecebidas != null && profissional.AvaliacoesRecebidas.Any()) {
                    profissional.AvaliacaoMedia = Math.Round(profissional.AvaliacoesRecebidas.Average(a => a.Nota), 1);
                    profissional.TotalAvaliacoes = profissional.AvaliacoesRecebidas.Count;
                } else {
                    profissional.AvaliacaoMedia = 0;
                    profissional.TotalAvaliacoes = 0;
                }
            }

            return View(profissionais);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AdicionarFavorito(string profissionalId) {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var favoritoExistente = await _context.Favoritos
                .FirstOrDefaultAsync(f => f.ClienteId == userId && f.ProfissionalId == profissionalId);

            if (favoritoExistente == null) {
                var favorito = new Favorito {
                    ClienteId = userId,
                    ProfissionalId = profissionalId,
                    DataAdicao = DateTime.UtcNow
                };

                _context.Favoritos.Add(favorito);
                await _context.SaveChangesAsync();

                TempData["SuccessMessage"] = "Profissional adicionado aos favoritos!";
            }

            return RedirectToAction(nameof(Favoritos));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RemoverFavorito(string profissionalId) {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var favorito = await _context.Favoritos
                .FirstOrDefaultAsync(f => f.ClienteId == userId && f.ProfissionalId == profissionalId);

            if (favorito != null) {
                _context.Favoritos.Remove(favorito);
                await _context.SaveChangesAsync();

                TempData["InfoMessage"] = "Profissional removido dos favoritos.";
            }

            return RedirectToAction(nameof(Favoritos));
        }

        // =============== DENÚNCIAS ===============

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> DenunciarProfissional(string id) {
            var profissional = await _context.Users.FindAsync(id);
            if (profissional == null) {
                return NotFound();
            }

            var model = new DenunciarProfissionalViewModel {
                ProfissionalId = id,
                ProfissionalNome = profissional.Nome,
                ProfissionalFoto = profissional.FotoPerfil,
                TiposDenuncia = Enum.GetValues(typeof(TipoDenuncia))
                    .Cast<TipoDenuncia>()
                    .Select(t => new SelectListItem {
                        Value = t.ToString(),
                        Text = t switch {
                            TipoDenuncia.ServicoInadequado => "Serviço Inadequado",
                            TipoDenuncia.ComportamentoInadequado => "Comportamento Inadequado",
                            TipoDenuncia.ConteudoInadequado => "Conteúdo Inadequado",
                            TipoDenuncia.Outro => "Outro",
                            _ => t.ToString()
                        }
                    }).ToList()
            };

            return PartialView("_DenunciarProfissionalModal", model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EnviarDenuncia([FromForm] DenunciarProfissionalViewModel model) {
            try {
                var denuncianteId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                if (string.IsNullOrEmpty(denuncianteId)) {
                    return Json(new { success = false, message = "Usuário não autenticado." });
                }

                if (!ModelState.IsValid) {
                    var errors = string.Join(", ", ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage));
                    return Json(new { success = false, message = errors });
                }

                var denuncia = new Denuncia {
                    DenuncianteId = denuncianteId,
                    DenunciadoId = model.ProfissionalId,
                    Tipo = model.Tipo,
                    Descricao = model.Descricao,
                    ServicoId = model.ServicoId,
                    Estado = EstadoDenuncia.Pendente,
                    DataDenuncia = DateTime.UtcNow
                };

                _context.Denuncias.Add(denuncia);
                await _context.SaveChangesAsync();

                return Json(new {
                    success = true,
                    message = "Denúncia enviada com sucesso! A nossa equipa irá analisar o caso em breve.",
                    denunciaId = denuncia.Id
                });
            } catch (Exception ex) {
                _logger.LogError(ex, "Erro ao processar denúncia");
                return Json(new { success = false, message = "Erro ao processar denúncia: " + ex.Message });
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetServicosProfissional(string profissionalId) {
            try {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                var servicos = await _context.Servicos
                    .Where(s => s.ProfissionalId == profissionalId && s.ClienteId == userId)
                    .Select(s => new {
                        s.Id,
                        s.Titulo,
                        s.DataSolicitacao
                    })
                    .OrderByDescending(s => s.DataSolicitacao)
                    .ToListAsync();

                return Json(servicos);
            } catch (Exception ex) {
                return Json(new { error = ex.Message });
            }
        }

        // =============== MÉTODOS AUXILIARES ===============

        private async Task EnviarMensagemSistema(string remetenteId, string destinatarioId, string texto) {
            var mensagem = new Mensagem {
                RemetenteId = remetenteId,
                DestinatarioId = destinatarioId,
                Texto = $"[SISTEMA] {texto}",
                DataEnvio = DateTime.UtcNow,
                IsLida = false,
                DeletedForSender = false,
                DeletedForReceiver = false
            };
            _context.Mensagens.Add(mensagem);
            await _context.SaveChangesAsync();
        }

        private async Task CarregarDadosCliente(string userId, DashboardViewModel viewModel) {
            viewModel.ServicosPendentes = await _context.Servicos
                .Include(s => s.Profissional)
                .Where(s => s.ClienteId == userId && s.Estado == EstadoServico.Pendente)
                .OrderByDescending(s => s.DataSolicitacao)
                .Take(5)
                .ToListAsync();

            viewModel.ServicosAtivos = await _context.Servicos
                .Include(s => s.Profissional)
                .Where(s => s.ClienteId == userId &&
                           (s.Estado == EstadoServico.Aceite ||
                            s.Estado == EstadoServico.EmProgresso ||
                            s.Estado == EstadoServico.AguardandoConfirmacao))
                .OrderByDescending(s => s.DataAceitacao ?? s.DataInicio ?? s.DataSolicitacao)
                .Take(5)
                .ToListAsync();

            viewModel.ServicosConcluidos = await _context.Servicos
                .Include(s => s.Profissional)
                .Where(s => s.ClienteId == userId &&
                           (s.Estado == EstadoServico.Concluido || s.Estado == EstadoServico.Cancelado))
                .OrderByDescending(s => s.DataConclusaoFinal ?? s.DataCancelamento ?? s.DataSolicitacao)
                .Take(5)
                .ToListAsync();

            viewModel.MensagensRecebidas = await _context.Mensagens
                .Include(m => m.Remetente)
                .Where(m => m.DestinatarioId == userId && !m.IsLida && !m.DeletedForReceiver)
                .OrderByDescending(m => m.DataEnvio)
                .Take(10)
                .ToListAsync();

            var favoritosIds = await _context.Favoritos
                .Where(f => f.ClienteId == userId)
                .Select(f => f.ProfissionalId)
                .ToListAsync();

            viewModel.Favoritos = await _context.Users
                .Where(u => favoritosIds.Contains(u.Id))
                .Take(6)
                .ToListAsync();
        }

        private async Task CarregarDadosProfissional(string userId, DashboardViewModel viewModel) {
            viewModel.ServicosPendentes = await _context.Servicos
                .Include(s => s.Cliente)
                .Where(s => s.ProfissionalId == userId && s.Estado == EstadoServico.Pendente)
                .OrderByDescending(s => s.DataSolicitacao)
                .Take(5)
                .ToListAsync();

            viewModel.ServicosAtivos = await _context.Servicos
                .Include(s => s.Cliente)
                .Where(s => s.ProfissionalId == userId &&
                           (s.Estado == EstadoServico.Aceite ||
                            s.Estado == EstadoServico.EmProgresso ||
                            s.Estado == EstadoServico.AguardandoConfirmacao))
                .OrderByDescending(s => s.DataAceitacao ?? s.DataInicio ?? s.DataSolicitacao)
                .Take(5)
                .ToListAsync();

            viewModel.ServicosConcluidos = await _context.Servicos
                .Include(s => s.Cliente)
                .Where(s => s.ProfissionalId == userId &&
                           (s.Estado == EstadoServico.Concluido || s.Estado == EstadoServico.Cancelado))
                .OrderByDescending(s => s.DataConclusaoFinal ?? s.DataCancelamento ?? s.DataSolicitacao)
                .Take(5)
                .ToListAsync();

            viewModel.MensagensRecebidas = await _context.Mensagens
                .Include(m => m.Remetente)
                .Where(m => m.DestinatarioId == userId && !m.IsLida && !m.DeletedForReceiver)
                .OrderByDescending(m => m.DataEnvio)
                .Take(10)
                .ToListAsync();

            viewModel.Estatisticas = new EstatisticasProfissional {
                TotalServicos = await _context.Servicos
                    .CountAsync(s => s.ProfissionalId == userId),
                ServicosConcluidos = await _context.Servicos
                    .CountAsync(s => s.ProfissionalId == userId && s.Estado == EstadoServico.Concluido),
                ServicosPendentes = await _context.Servicos
                    .CountAsync(s => s.ProfissionalId == userId && s.Estado == EstadoServico.Pendente),
                AvaliacaoMedia = await _context.Avaliacoes
                    .Where(a => a.AvaliadoId == userId)
                    .Select(a => (double?)a.Nota)
                    .DefaultIfEmpty()
                    .AverageAsync() ?? 0,
                ReceitaTotal = (decimal)((await _context.Servicos
                    .Where(s => s.ProfissionalId == userId && s.Estado == EstadoServico.Concluido)
                    .Select(s => (double?)s.PrecoAcordado)
                    .SumAsync()) ?? 0)
            };

            viewModel.AvaliacoesRecebidas = await _context.Avaliacoes
                .Include(a => a.Avaliador)
                .Where(a => a.AvaliadoId == userId)
                .OrderByDescending(a => a.DataAvaliacao)
                .Take(5)
                .ToListAsync();
        }
    }
}