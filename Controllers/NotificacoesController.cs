using EDSG.Data;
using EDSG.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace EDSG.Controllers {
    [Authorize]
    [Route("api/[controller]")]
    public class NotificacoesController : Controller {
        private readonly AppDbContext _context;
        private readonly ILogger<NotificacoesController> _logger;

        public NotificacoesController(AppDbContext context, ILogger<NotificacoesController> logger) {
            _context = context;
            _logger = logger;
        }

        // GET: api/notificacoes/servicos-pendentes
        [HttpGet("servicos-pendentes")]
        public async Task<IActionResult> GetServicosPendentes() {
            try {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var modo = HttpContext.Session.GetString("DashboardMode") ?? "Cliente";

                // Apenas profissionais veem pedidos pendentes
                if (modo != "Profissional") {
                    return Json(new { count = 0, items = new List<object>() });
                }

                var servicosPendentes = await _context.Servicos
                    .Include(s => s.Cliente)
                    .Where(s => s.ProfissionalId == userId && s.Estado == EstadoServico.Pendente)
                    .OrderByDescending(s => s.DataSolicitacao)
                    .Take(5)
                    .Select(s => new {
                        s.Id,
                        s.Titulo,
                        ClienteNome = s.Cliente.Nome,
                        DataSolicitacao = s.DataSolicitacao.ToString("HH:mm"),
                        Preco = s.PrecoAcordado.ToString("F2")
                    })
                    .ToListAsync();

                return Json(new {
                    count = servicosPendentes.Count,
                    items = servicosPendentes
                });
            } catch (Exception ex) {
                _logger.LogError(ex, "Erro ao buscar serviços pendentes");
                return Json(new { count = 0, items = new List<object>() });
            }
        }

        // GET: api/notificacoes/atualizacoes-servicos
        [HttpGet("atualizacoes-servicos")]
        public async Task<IActionResult> GetAtualizacoesServicos(DateTime? ultimaVerificacao) {
            try {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var modo = HttpContext.Session.GetString("DashboardMode") ?? "Cliente";

                if (string.IsNullOrEmpty(userId)) {
                    return Json(new { atualizacoes = new List<object>() });
                }

                // Se não foi passada data, buscar últimos 5 minutos
                var dataLimite = ultimaVerificacao ?? DateTime.UtcNow.AddMinutes(-5);

                IQueryable<Servico> query;

                if (modo == "Profissional") {
                    query = _context.Servicos
                        .Include(s => s.Cliente)
                        .Where(s => s.ProfissionalId == userId);
                } else {
                    query = _context.Servicos
                        .Include(s => s.Profissional)
                        .Where(s => s.ClienteId == userId);
                }

                var atualizacoes = await query
                    .Where(s => s.UltimaAtualizacao > dataLimite ||
                                s.DataSolicitacao > dataLimite ||
                                s.DataAceitacao > dataLimite ||
                                s.DataConclusaoProfissional > dataLimite ||
                                s.DataConfirmacaoCliente > dataLimite)
                    .OrderByDescending(s => s.UltimaAtualizacao ?? s.DataSolicitacao)
                    .Take(10)
                    .Select(s => new {
                        s.Id,
                        s.Titulo,
                        Estado = s.Estado.ToString(),
                        OutraParte = modo == "Profissional" ? s.Cliente.Nome : s.Profissional.Nome,
                        Data = (s.UltimaAtualizacao ?? s.DataSolicitacao).ToString("HH:mm"),
                        Mensagem = modo == "Profissional"
                            ? GetMensagemProfissional(s.Estado)
                            : GetMensagemCliente(s.Estado)
                    })
                    .ToListAsync();

                return Json(new { atualizacoes });
            } catch (Exception ex) {
                _logger.LogError(ex, "Erro ao buscar atualizações");
                return Json(new { atualizacoes = new List<object>() });
            }
        }

        private string GetMensagemProfissional(EstadoServico estado) {
            return estado switch {
                EstadoServico.Pendente => "Novo pedido de serviço recebido",
                EstadoServico.Aceite => "Pedido aceite, aguardando início",
                EstadoServico.EmProgresso => "Serviço em andamento",
                EstadoServico.AguardandoConfirmacao => "Serviço concluído, aguardando cliente",
                EstadoServico.Concluido => "Serviço concluído e confirmado",
                EstadoServico.Cancelado => "Serviço cancelado",
                _ => "Atualização no serviço"
            };
        }

        private string GetMensagemCliente(EstadoServico estado) {
            return estado switch {
                EstadoServico.Pendente => "Aguardando resposta do profissional",
                EstadoServico.Aceite => "Serviço aceite pelo profissional",
                EstadoServico.EmProgresso => "Serviço em andamento",
                EstadoServico.AguardandoConfirmacao => "Profissional concluiu, confirme",
                EstadoServico.Concluido => "Serviço concluído com sucesso",
                EstadoServico.Cancelado => "Serviço cancelado",
                _ => "Atualização no serviço"
            };
        }
    }
}