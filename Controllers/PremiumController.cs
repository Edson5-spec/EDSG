using EDSG.Data;
using EDSG.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Stripe;
using System.Security.Claims;

namespace EDSG.Controllers
{
    public class PremiumController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IConfiguration _configuration;
        private readonly ILogger<PremiumController> _logger;

        public PremiumController(
            AppDbContext context,
            UserManager<ApplicationUser> userManager,
            IConfiguration configuration,
            ILogger<PremiumController> logger)
        {
            _context = context;
            _userManager = userManager;
            _configuration = configuration;
            _logger = logger;
        }

        // GET: Premium/Beneficios (Página Única)
        [AllowAnonymous]
        public async Task<IActionResult> Beneficios()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = userId != null ? await _userManager.FindByIdAsync(userId) : null;

            var transactions = userId != null
                ? await _context.PremiumTransactions
                    .Where(t => t.UserId == userId)
                    .OrderByDescending(t => t.TransactionDate)
                    .Take(5)
                    .ToListAsync()
                : new List<PremiumTransaction>();

            var viewModel = new PremiumViewModel
            {
                Benefits = GetPremiumBenefits(),
                Testimonials = GetTestimonials(),
                Plans = GetPricingPlans(),
                IsAuthenticated = User.Identity.IsAuthenticated,
                IsPremium = user?.PremiumAtivo ?? false,
                CurrentPlan = GetPlanName(user),
                PremiumExpiryDate = user?.PremiumExpiryDate,
                DaysRemaining = user?.DiasRestantesPremium ?? 0,
                AutoRenew = user?.AutoRenew ?? true,
                PremiumStatus = user?.PremiumStatus ?? EDSG.Models.PremiumStatus.Inativo,
                StripeSubscriptionId = user?.StripeSubscriptionId,
                RecentTransactions = transactions
            };

            ViewBag.StripePublishableKey = _configuration["Stripe:PublishableKey"] ?? "";

            return View(viewModel);
        }

        // POST: Premium/CriarSessaoCheckout
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CriarSessaoCheckout([FromForm] string planoId)
        {
            try
            {
                _logger.LogInformation($"Iniciando criação de sessão para plano: {planoId}");

                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var user = await _userManager.FindByIdAsync(userId);

                if (user == null)
                {
                    return Json(new { error = "Utilizador não encontrado" });
                }

                var plan = GetPricingPlans().FirstOrDefault(p => p.Id == planoId);
                if (plan == null)
                {
                    return Json(new { error = "Plano inválido" });
                }

                var secretKey = _configuration["Stripe:SecretKey"];
                if (string.IsNullOrEmpty(secretKey))
                {
                    _logger.LogError("Stripe Secret Key não configurada");
                    return Json(new { error = "Erro de configuração do Stripe" });
                }

                StripeConfiguration.ApiKey = secretKey;

                var domain = $"{Request.Scheme}://{Request.Host}";

                var options = new Stripe.Checkout.SessionCreateOptions
                {
                    PaymentMethodTypes = new List<string> { "card" },
                    LineItems = new List<Stripe.Checkout.SessionLineItemOptions>
                    {
                        new Stripe.Checkout.SessionLineItemOptions
                        {
                            PriceData = new Stripe.Checkout.SessionLineItemPriceDataOptions
                            {
                                UnitAmount = (long)(plan.Price * 100),
                                Currency = "eur",
                                ProductData = new Stripe.Checkout.SessionLineItemPriceDataProductDataOptions
                                {
                                    Name = $"Plano {plan.Name} - EDSG Premium",
                                    Description = plan.Description,
                                },
                                Recurring = new Stripe.Checkout.SessionLineItemPriceDataRecurringOptions
                                {
                                    Interval = plan.Period == "ano" ? "year" : "month",
                                    IntervalCount = 1
                                }
                            },
                            Quantity = 1,
                        }
                    },
                    Mode = "subscription",
                    SuccessUrl = $"{domain}/Premium/Sucesso?session_id={{CHECKOUT_SESSION_ID}}",
                    CancelUrl = $"{domain}/Premium/Beneficios",
                    CustomerEmail = user.Email,
                    Metadata = new Dictionary<string, string>
                    {
                        { "user_id", userId },
                        { "plan_id", planoId },
                        { "plan_name", plan.Name }
                    }
                };

                var service = new Stripe.Checkout.SessionService();
                var session = await service.CreateAsync(options);

                return Json(new { id = session.Id });
            }
            catch (StripeException stripeEx)
            {
                _logger.LogError(stripeEx, "Erro do Stripe");
                return Json(new { error = stripeEx.Message });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao criar sessão");
                return Json(new { error = "Erro ao processar pagamento" });
            }
        }

        // GET: Premium/Sucesso
        public async Task<IActionResult> Sucesso(string session_id)
        {
            try
            {
                _logger.LogInformation($"Processando sucesso de pagamento: {session_id}");

                if (string.IsNullOrEmpty(session_id))
                {
                    TempData["ErrorMessage"] = "Sessão inválida";
                    return RedirectToAction(nameof(Beneficios));
                }

                var secretKey = _configuration["Stripe:SecretKey"];
                if (!string.IsNullOrEmpty(secretKey))
                {
                    StripeConfiguration.ApiKey = secretKey;
                }

                var service = new Stripe.Checkout.SessionService();
                var session = await service.GetAsync(session_id);

                if (session.PaymentStatus == "paid")
                {
                    var userId = session.Metadata["user_id"];
                    var planId = session.Metadata["plan_id"];
                    var user = await _userManager.FindByIdAsync(userId);

                    if (user != null)
                    {
                        var plan = GetPricingPlans().First(p => p.Id == planId);
                        var expiryDate = GetExpiryDate(planId);

                        user.IsPremium = true;
                        user.PremiumExpiryDate = expiryDate;
                        user.LastPremiumUpdate = DateTime.UtcNow;
                        user.StripeCustomerId = session.CustomerId;
                        user.StripeSubscriptionId = session.SubscriptionId;
                        user.PremiumStatus = EDSG.Models.PremiumStatus.Ativo;
                        user.AutoRenew = true;

                        var result = await _userManager.UpdateAsync(user);

                        if (result.Succeeded)
                        {
                            var transaction = new PremiumTransaction
                            {
                                UserId = userId,
                                PlanType = planId,
                                PlanName = plan.Name,
                                Amount = plan.Price,
                                TransactionDate = DateTime.UtcNow,
                                Status = "completed",
                                PaymentMethod = "stripe",
                                PaymentReference = session.PaymentIntentId,
                                ExpiryDate = expiryDate,
                                AutoRenew = true,
                                InvoiceNumber = GenerateInvoiceNumber()
                            };

                            _context.PremiumTransactions.Add(transaction);
                            await _context.SaveChangesAsync();

                            TempData["SuccessMessage"] = "Pagamento confirmado! Agora é membro Premium da EDSG!";
                            return RedirectToAction(nameof(Beneficios));
                        }
                    }
                }

                TempData["ErrorMessage"] = "Erro ao confirmar pagamento. Contacte o suporte.";
                return RedirectToAction(nameof(Beneficios));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao processar sucesso");
                TempData["ErrorMessage"] = "Erro ao processar pagamento";
                return RedirectToAction(nameof(Beneficios));
            }
        }

        // POST: Premium/CancelarAssinatura
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CancelarAssinatura()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var user = await _userManager.FindByIdAsync(userId);

                if (user == null)
                    return Json(new { success = false, message = "Utilizador não encontrado" });

                if (!user.IsPremium)
                    return Json(new { success = false, message = "Não tem assinatura ativa" });

                if (!string.IsNullOrEmpty(user.StripeSubscriptionId))
                {
                    StripeConfiguration.ApiKey = _configuration["Stripe:SecretKey"];

                    var subscriptionService = new SubscriptionService();
                    await subscriptionService.UpdateAsync(user.StripeSubscriptionId, new SubscriptionUpdateOptions
                    {
                        CancelAtPeriodEnd = true
                    });
                }

                user.AutoRenew = false;
                user.PremiumStatus = EDSG.Models.PremiumStatus.Cancelado;
                user.LastPremiumUpdate = DateTime.UtcNow;
                user.CancelAtPeriodEnd = DateTime.UtcNow;

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    var expiryDate = user.PremiumExpiryDate?.ToString("dd/MM/yyyy") ?? "data indefinida";

                    return Json(new
                    {
                        success = true,
                        message = $"Renovação automática cancelada. O seu acesso Premium continua até {expiryDate}",
                        autoRenew = false,
                        status = "cancelado"
                    });
                }

                return Json(new { success = false, message = "Erro ao cancelar renovação" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao cancelar");
                return Json(new { success = false, message = "Erro ao processar cancelamento" });
            }
        }

        // POST: Premium/ReativarAssinatura
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ReativarAssinatura()
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var user = await _userManager.FindByIdAsync(userId);

                if (user == null)
                    return Json(new { success = false, message = "Utilizador não encontrado" });

                if (!user.IsPremium)
                    return Json(new { success = false, message = "Não tem assinatura ativa" });

                if (!string.IsNullOrEmpty(user.StripeSubscriptionId))
                {
                    StripeConfiguration.ApiKey = _configuration["Stripe:SecretKey"];

                    var subscriptionService = new SubscriptionService();
                    await subscriptionService.UpdateAsync(user.StripeSubscriptionId, new SubscriptionUpdateOptions
                    {
                        CancelAtPeriodEnd = false
                    });
                }

                user.AutoRenew = true;
                user.PremiumStatus = EDSG.Models.PremiumStatus.Ativo;
                user.LastPremiumUpdate = DateTime.UtcNow;
                user.CancelAtPeriodEnd = null;

                var result = await _userManager.UpdateAsync(user);

                if (result.Succeeded)
                {
                    var expiryDate = user.PremiumExpiryDate?.ToString("dd/MM/yyyy") ?? "data indefinida";

                    return Json(new
                    {
                        success = true,
                        message = $"Renovação automática reativada. A sua assinatura será renovada em {expiryDate}",
                        autoRenew = true,
                        status = "ativo"
                    });
                }

                return Json(new { success = false, message = "Erro ao reativar renovação" });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao reativar");
                return Json(new { success = false, message = "Erro ao processar reativação" });
            }
        }

        // GET: Premium/DownloadFatura
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DownloadFatura(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var transaction = await _context.PremiumTransactions
                .FirstOrDefaultAsync(t => t.Id == id && t.UserId == userId);

            if (transaction == null)
                return NotFound();

            var html = GenerateInvoiceHtml(transaction, await _userManager.FindByIdAsync(userId));

            return File(System.Text.Encoding.UTF8.GetBytes(html), "text/html", $"fatura_{transaction.InvoiceNumber ?? transaction.Id.ToString()}.html");
        }
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SalvarNif([FromForm] string nif)
        {
            try
            {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
                var user = await _userManager.FindByIdAsync(userId);

                if (user == null)
                {
                    return Json(new { success = false });
                }

                user.NIF = nif;
                await _userManager.UpdateAsync(user);

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao salvar NIF");
                return Json(new { success = false });
            }
        }
        #region Métodos Auxiliares

        private DateTime GetExpiryDate(string planType)
        {
            return planType switch
            {
                "monthly" => DateTime.UtcNow.AddMonths(1),
                "yearly" => DateTime.UtcNow.AddYears(1),
                "professional" => DateTime.UtcNow.AddMonths(1),
                _ => DateTime.UtcNow.AddMonths(1)
            };
        }

        private string GetPlanName(ApplicationUser? user)
        {
            if (user == null || !user.PremiumAtivo)
                return "Nenhum";

            var lastTransaction = _context.PremiumTransactions
                .Where(t => t.UserId == user.Id && t.Status == "completed")
                .OrderByDescending(t => t.TransactionDate)
                .FirstOrDefault();

            if (lastTransaction != null && !string.IsNullOrEmpty(lastTransaction.PlanName))
            {
                return lastTransaction.PlanName;
            }

            if (lastTransaction != null)
            {
                return lastTransaction.PlanType switch
                {
                    "monthly" => "Premium Mensal",
                    "yearly" => "Premium Anual",
                    "professional" => "Premium Profissional",
                    _ => "Premium"
                };
            }

            return "Premium";
        }

        private string GenerateInvoiceNumber()
        {
            return $"INV-{DateTime.UtcNow:yyyyMMdd}-{Guid.NewGuid().ToString().Substring(0, 8).ToUpper()}";
        }

        private string GenerateInvoiceHtml(PremiumTransaction transaction, ApplicationUser user)
        {
            var planName = !string.IsNullOrEmpty(transaction.PlanName) ? transaction.PlanName :
                          (transaction.PlanType switch
                          {
                              "monthly" => "Plano Mensal",
                              "yearly" => "Plano Anual",
                              "professional" => "Plano Profissional",
                              _ => transaction.PlanType
                          });

            var invoiceNumber = transaction.InvoiceNumber ?? $"INV-{transaction.Id}";

            return $@"
            <!DOCTYPE html>
            <html lang='pt'>
            <head>
                <meta charset='utf-8'>
                <title>Fatura #{invoiceNumber}</title>
                <style>
                    body {{ font-family: 'Segoe UI', Arial, sans-serif; margin: 40px; background-color: #f5f5f5; }}
                    .invoice-container {{ max-width: 800px; margin: 0 auto; background: white; padding: 30px; border-radius: 16px; box-shadow: 0 4px 20px rgba(0,0,0,0.1); }}
                    .invoice-header {{ border-bottom: 2px solid #667eea; padding-bottom: 20px; margin-bottom: 20px; overflow: hidden; }}
                    .company-info {{ float: left; }}
                    .company-info h2 {{ color: #667eea; margin: 0 0 10px 0; }}
                    .invoice-info {{ float: right; text-align: right; }}
                    .invoice-info h3 {{ color: #333; margin: 0 0 10px 0; }}
                    .clear {{ clear: both; }}
                    .client-info {{ background: #f8fafc; padding: 15px; border-radius: 8px; margin-bottom: 20px; }}
                    table {{ width: 100%; border-collapse: collapse; margin: 20px 0; }}
                    th {{ background: linear-gradient(135deg, #667eea 0%, #764ba2 100%); color: white; padding: 12px; text-align: left; }}
                    td {{ padding: 12px; border-bottom: 1px solid #e2e8f0; }}
                    .total {{ font-size: 1.3em; font-weight: bold; text-align: right; margin-top: 20px; padding: 15px; background: #f8fafc; border-radius: 8px; }}
                    .footer {{ margin-top: 40px; font-size: 0.9em; color: #666; text-align: center; border-top: 1px solid #e2e8f0; padding-top: 20px; }}
                    .status-badge {{ background: #10b981; color: white; padding: 4px 12px; border-radius: 50px; display: inline-block; font-size: 0.8rem; }}
                </style>
            </head>
            <body>
                <div class='invoice-container'>
                    <div class='invoice-header'>
                        <div class='company-info'>
                            <h2>EDSG - Ecossistema Digital de Serviços Geridos</h2>
                            <p>info@edsg.pt | www.edsg.pt</p>
                            <p>NIF: 123456789</p>
                        </div>
                        <div class='invoice-info'>
                            <h3>Fatura #{invoiceNumber}</h3>
                            <p>Data: {transaction.TransactionDate:dd/MM/yyyy}</p>
                            <p>Referência: {transaction.PaymentReference}</p>
                            <span class='status-badge'>PAGO</span>
                        </div>
                        <div class='clear'></div>
                    </div>

                    <div class='client-info'>
                        <h4>Cliente:</h4>
                        <p><strong>{user.Nome}</strong><br>
                        Email: {user.Email}<br>
                        NIF: {user.NIF ?? "---"}<br>
                        ID: {user.Id}</p>
                    </div>

                    <table>
                        <thead>
                            <tr>
                                <th>Descrição</th>
                                <th>Quantidade</th>
                                <th>Preço Unitário</th>
                                <th>Total (EUR)</th>
                            </tr>
                        </thead>
                        <tbody>
                            <tr>
                                <td>Assinatura {planName} - EDSG Premium</td>
                                <td>1</td>
                                <td>€{transaction.Amount:F2}</td>
                                <td><strong>€{transaction.Amount:F2}</strong></td>
                            </tr>
                        </tbody>
                    </table>

                    <div class='total'>
                        Total (com IVA incluído): €{transaction.Amount:F2}
                    </div>

                    <div class='footer'>
                        <p>Este documento serve como comprovativo de pagamento.</p>
                        <p>Obrigado por fazer parte da EDSG Premium!</p>
                        <p><small>Processado por Stripe • ID: {transaction.PaymentReference}</small></p>
                    </div>
                </div>
            </body>
            </html>";
        }

        private List<PremiumBenefit> GetPremiumBenefits()
        {
            return new List<PremiumBenefit>
            {
                new PremiumBenefit
                {
                    Title = "Destaque nos Resultados",
                    Description = "O seu perfil aparece no topo das pesquisas",
                    LongDescription = "Quando um cliente pesquisa, os perfis Premium aparecem primeiro, garantindo mais visualizações.",
                    Icon = "bi-star-fill",
                    Color = "primary"
                },
                new PremiumBenefit
                {
                    Title = "Selo Verificado",
                    Description = "Selo de verificação para maior credibilidade",
                    LongDescription = "O selo verificado mostra aos clientes que é um profissional confiável.",
                    Icon = "bi-patch-check-fill",
                    Color = "success"
                },
                new PremiumBenefit
                {
                    Title = "Estatísticas Avançadas",
                    Description = "Acompanhe o desempenho do seu perfil",
                    LongDescription = "Visualizações, contactos e conversões num dashboard exclusivo.",
                    Icon = "bi-graph-up-arrow",
                    Color = "info"
                },
                new PremiumBenefit
                {
                    Title = "Suporte Prioritário",
                    Description = "Atendimento exclusivo e resposta rápida",
                    LongDescription = "As suas questões são respondidas em até 2 horas em dias úteis.",
                    Icon = "bi-headset",
                    Color = "warning"
                },
                new PremiumBenefit
                {
                    Title = "Sem Anúncios",
                    Description = "Experiência limpa sem distrações",
                    LongDescription = "Navegue na plataforma sem anúncios e foque no seu negócio.",
                    Icon = "bi-slash-circle",
                    Color = "danger"
                },
                new PremiumBenefit
                {
                    Title = "Mais Serviços",
                    Description = "Crie mais serviços profissionais",
                    LongDescription = "No plano gratuito pode criar 3 serviços. Com Premium pode criar até 20.",
                    Icon = "bi-grid-3x3-gap-fill",
                    Color = "secondary"
                },
                new PremiumBenefit
                {
                    Title = "Portfólio Ampliado",
                    Description = "Mais itens no seu portfólio",
                    LongDescription = "Aumente o seu portfólio de 5 para 50 itens, mostrando mais dos seus trabalhos.",
                    Icon = "bi-images",
                    Color = "purple"
                },
                new PremiumBenefit
                {
                    Title = "Destaque na Página Inicial",
                    Description = "Apareça na página principal",
                    LongDescription = "Os profissionais Premium têm destaque na página inicial da EDSG.",
                    Icon = "bi-house-heart-fill",
                    Color = "pink"
                }
            };
        }

        private List<Testimonial> GetTestimonials()
        {
            return new List<Testimonial>
            {
                new Testimonial
                {
                    Name = "Carlos Silva",
                    Profession = "Designer Gráfico",
                    Comment = "Com o Premium, tripliquei os meus clientes! O destaque nas pesquisas fez toda a diferença.",
                    Rating = 5,
                    AvatarColor = "primary"
                },
                new Testimonial
                {
                    Name = "Ana Rodrigues",
                    Profession = "Programadora",
                    Comment = "O selo verificado transmitiu mais confiança aos clientes. Recomendo a todos!",
                    Rating = 5,
                    AvatarColor = "success"
                },
                new Testimonial
                {
                    Name = "Miguel Santos",
                    Profession = "Consultor",
                    Comment = "As estatísticas ajudam-me a perceber melhor o meu público e a otimizar os serviços.",
                    Rating = 5,
                    AvatarColor = "warning"
                },
                new Testimonial
                {
                    Name = "Sofia Martins",
                    Profession = "Fotógrafa",
                    Comment = "O suporte prioritário é incrível! Sempre que precisei, responderam em minutos.",
                    Rating = 5,
                    AvatarColor = "info"
                }
            };
        }

        private List<PricingPlan> GetPricingPlans()
        {
            return new List<PricingPlan>
            {
                new PricingPlan
                {
                    Name = "Premium Mensal",
                    Id = "monthly",
                    Price = 4.99m,
                    Period = "mês",
                    Description = "Ideal para começar",
                    Features = new List<string>
                    {
                        "Destaque nos resultados de pesquisa",
                        "Selo verificado no perfil",
                        "Aparece primeiro nas buscas",
                        "Sem anúncios",
                        "Crie até 10 serviços profissionais",
                        "Até 20 itens no portfólio"
                    },
                    IsPopular = false,
                    Icon = "bi-star",
                    Color = "primary",
                    BadgeText = "MAIS ACESSÍVEL",
                    BadgeColor = "primary"
                },

                new PricingPlan
                {
                    Name = "Premium Anual",
                    Id = "yearly",
                    Price = 39.99m,
                    Period = "ano",
                    Description = "Mais económico",
                    Features = new List<string>
                    {
                        "Todos os benefícios do plano mensal",
                        "2 meses grátis (economia de 33%)",
                        "Suporte prioritário por email",
                        "Destaque máximo nos resultados",
                        "Crie até 20 serviços profissionais",
                        "Até 50 itens no portfólio",
                        "Estatísticas detalhadas do perfil"
                    },
                    IsPopular = true,
                    Icon = "bi-gem",
                    Color = "success",
                    Savings = "Economize €20",
                    BadgeText = "MAIS POPULAR",
                    BadgeColor = "success"
                },

                new PricingPlan
                {
                    Name = "Premium Profissional",
                    Id = "professional",
                    Price = 9.99m,
                    Period = "mês",
                    Description = "Para profissionais estabelecidos",
                    Features = new List<string>
                    {
                        "Todos os benefícios dos planos anteriores",
                        "Perfil verificado em destaque máximo",
                        "Crie serviços profissionais ilimitados",
                        "Itens de portfólio ilimitados",
                        "Estatísticas avançadas",
                        "Suporte prioritário 24h",
                        "Destaque na página inicial"
                    },
                    IsPopular = false,
                    Icon = "bi-award",
                    Color = "warning",
                    BadgeText = "PROFISSIONAL",
                    BadgeColor = "warning"
                }
            };
        }

        #endregion
    }

    #region ViewModels

    public class PremiumViewModel
    {
        public List<PremiumBenefit> Benefits { get; set; } = new();
        public List<Testimonial> Testimonials { get; set; } = new();
        public List<PricingPlan> Plans { get; set; } = new();
        public bool IsAuthenticated { get; set; }
        public bool IsPremium { get; set; }
        public string? CurrentPlan { get; set; }
        public DateTime? PremiumExpiryDate { get; set; }
        public int DaysRemaining { get; set; }
        public bool AutoRenew { get; set; }
        public PremiumStatus PremiumStatus { get; set; }
        public string? StripeSubscriptionId { get; set; }
        public List<PremiumTransaction> RecentTransactions { get; set; } = new();
    }

    public class PremiumBenefit
    {
        public string Title { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string LongDescription { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string Color { get; set; } = string.Empty;
    }

    public class Testimonial
    {
        public string Name { get; set; } = string.Empty;
        public string Profession { get; set; } = string.Empty;
        public string Comment { get; set; } = string.Empty;
        public int Rating { get; set; }
        public string AvatarColor { get; set; } = string.Empty;
    }

    public class PricingPlan
    {
        public string Name { get; set; } = string.Empty;
        public string Id { get; set; } = string.Empty;
        public decimal Price { get; set; }
        public string Period { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public List<string> Features { get; set; } = new();
        public bool IsPopular { get; set; }
        public string Icon { get; set; } = "bi-star";
        public string Color { get; set; } = "primary";
        public string? Savings { get; set; }
        public string? BadgeText { get; set; }
        public string? BadgeColor { get; set; }
    }

    #endregion
}