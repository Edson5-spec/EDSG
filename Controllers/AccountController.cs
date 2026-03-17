using EDSG.Data;
using EDSG.Models;
using EDSG.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Security.Claims;
using System.Text.Json;

namespace EDSG.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly ILogger<AccountController> _logger;
        private readonly AppDbContext _context;
        private readonly IEmailService _emailService;
        private readonly IWebHostEnvironment _environment;
        private readonly CategoriaHelper _categoriaHelper;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            ILogger<AccountController> logger,
            AppDbContext context,
            IEmailService emailService,
            IWebHostEnvironment environment)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
            _context = context;
            _emailService = emailService;
            _environment = environment;
            _categoriaHelper = new CategoriaHelper(context);
        }

        // GET: Account/Register
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Register()
        {
            return View();
        }

        // POST: Account/Register
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = new ApplicationUser
                {
                    UserName = model.Email,
                    Email = model.Email,
                    Nome = model.Nome,
                    Localizacao = model.Localizacao,
                    IsActive = true,
                    DataRegistro = DateTime.UtcNow
                };

                var result = await _userManager.CreateAsync(user, model.Password);
                if (result.Succeeded)
                {
                    await _userManager.AddToRoleAsync(user, "Client");

                    // Enviar email de boas-vindas com tratamento de erro
                    try
                    {
                        await _emailService.SendWelcomeEmailAsync(user.Email, user.Nome);
                        _logger.LogInformation("Email de boas-vindas enviado para {Email}", user.Email);
                        TempData["SuccessMessage"] = "Conta criada com sucesso! Um email de boas-vindas foi enviado.";
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Erro ao enviar email de boas-vindas para {Email}", user.Email);
                        TempData["SuccessMessage"] = "Conta criada com sucesso! (Falha no envio do email)";
                    }

                    await _signInManager.SignInAsync(user, isPersistent: false);
                    HttpContext.Session.SetString("DashboardMode", "Cliente");

                    _logger.LogInformation("Novo utilizador registado: {Email}", user.Email);
                    return RedirectToAction("Index", "Home");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            return View(model);
        }

        // GET: Account/Login
        [HttpGet]
        [AllowAnonymous]
        public IActionResult Login(string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;
            return View();
        }

        // POST: Account/Login
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
        {
            ViewData["ReturnUrl"] = returnUrl;

            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByEmailAsync(model.Email);
                if (user != null && !user.IsActive)
                {
                    ModelState.AddModelError(string.Empty, "Esta conta foi desativada. Contacte o administrador.");
                    return View(model);
                }

                var result = await _signInManager.PasswordSignInAsync(
                    model.Email, model.Password, model.RememberMe, lockoutOnFailure: false);

                if (result.Succeeded)
                {
                    HttpContext.Session.SetString("DashboardMode", "Cliente");
                    _logger.LogInformation("Utilizador autenticado: {Email}", model.Email);

                    if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                    {
                        return Redirect(returnUrl);
                    }
                    return RedirectToAction("Index", "Home");
                }

                ModelState.AddModelError(string.Empty, "Email ou palavra-passe incorretos.");
            }

            return View(model);
        }

        // POST: Account/Logout
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            HttpContext.Session.Clear();
            _logger.LogInformation("Utilizador deslogado.");
            return RedirectToAction("Index", "Home");
        }

        // GET: Account/Profile
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> Profile()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            ViewBag.CategoriasExistentes = await _categoriaHelper.GetCategoriasExistentes();

            // Verificar se é conta Google
            var logins = await _userManager.GetLoginsAsync(user);
            ViewBag.IsGoogleAccount = logins.Any(l => l.LoginProvider == "Google");
            ViewBag.HasPassword = await _userManager.HasPasswordAsync(user);

            // Informações de Premium
            ViewBag.IsPremium = user.IsPremium;
            ViewBag.PremiumPlan = GetPremiumPlanName(user);
            ViewBag.PremiumExpiryDate = user.PremiumExpiryDate;
            ViewBag.AutoRenew = user.AutoRenew;
            ViewBag.PremiumStatus = user.PremiumStatus.ToString();

            _logger.LogInformation($"Perfil carregado para {user.Email}");

            var model = new ProfileViewModel
            {
                Nome = user.Nome,
                Email = user.Email,
                Localizacao = user.Localizacao,
                Categoria = user.Categoria,
                Especialidade = user.Especialidade,
                PrecoBase = user.PrecoBase,
                Bio = user.Bio,
                FotoPerfilUrl = user.FotoPerfil,
                PortfolioFilePath = user.PortfolioFile,
                PortfolioFileName = user.PortfolioFileName
            };

            return View(model);
        }

        // POST: Account/Profile
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Profile(ProfileViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return NotFound();
                }

                user.Nome = model.Nome;
                user.Localizacao = model.Localizacao;
                user.Categoria = model.Categoria;
                user.Especialidade = model.Especialidade;
                user.PrecoBase = model.PrecoBase;
                user.Bio = model.Bio;
                user.UltimaAtualizacao = DateTime.UtcNow;

                if (!string.IsNullOrEmpty(model.Categoria))
                {
                    await _categoriaHelper.AddCategoria(model.Categoria);
                }

                var removePhoto = Request.Form["RemovePhoto"] == "true";

                if (removePhoto && !string.IsNullOrEmpty(user.FotoPerfil))
                {
                    var oldFilePath = Path.Combine(_environment.WebRootPath, user.FotoPerfil.TrimStart('/'));
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                    user.FotoPerfil = null;
                }
                else if (model.FotoPerfil != null && model.FotoPerfil.Length > 0)
                {
                    try
                    {
                        var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "profile");
                        if (!Directory.Exists(uploadsFolder))
                        {
                            Directory.CreateDirectory(uploadsFolder);
                        }

                        var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(model.FotoPerfil.FileName)}";
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await model.FotoPerfil.CopyToAsync(stream);
                        }

                        if (!string.IsNullOrEmpty(user.FotoPerfil))
                        {
                            var oldFilePath = Path.Combine(_environment.WebRootPath, user.FotoPerfil.TrimStart('/'));
                            if (System.IO.File.Exists(oldFilePath))
                            {
                                System.IO.File.Delete(oldFilePath);
                            }
                        }

                        user.FotoPerfil = $"/uploads/profile/{uniqueFileName}";
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Erro ao fazer upload da foto de perfil");
                        TempData["ErrorMessage"] = "Erro ao fazer upload da foto. Tente novamente.";
                    }
                }

                var removePortfolio = Request.Form["RemovePortfolio"] == "true";

                if (removePortfolio && !string.IsNullOrEmpty(user.PortfolioFile))
                {
                    var oldFilePath = Path.Combine(_environment.WebRootPath, user.PortfolioFile.TrimStart('/'));
                    if (System.IO.File.Exists(oldFilePath))
                    {
                        System.IO.File.Delete(oldFilePath);
                    }
                    user.PortfolioFile = null;
                    user.PortfolioFileName = null;
                }
                else if (model.PortfolioFile != null && model.PortfolioFile.Length > 0)
                {
                    try
                    {
                        var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "portfolio");
                        if (!Directory.Exists(uploadsFolder))
                        {
                            Directory.CreateDirectory(uploadsFolder);
                        }

                        var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(model.PortfolioFile.FileName)}";
                        var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                        using (var stream = new FileStream(filePath, FileMode.Create))
                        {
                            await model.PortfolioFile.CopyToAsync(stream);
                        }

                        if (!string.IsNullOrEmpty(user.PortfolioFile))
                        {
                            var oldFilePath = Path.Combine(_environment.WebRootPath, user.PortfolioFile.TrimStart('/'));
                            if (System.IO.File.Exists(oldFilePath))
                            {
                                System.IO.File.Delete(oldFilePath);
                            }
                        }

                        user.PortfolioFile = $"/uploads/portfolio/{uniqueFileName}";
                        user.PortfolioFileName = model.PortfolioFile.FileName;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Erro ao fazer upload do portfólio");
                        TempData["ErrorMessage"] = "Erro ao fazer upload do portfólio. Tente novamente.";
                    }
                }

                var result = await _userManager.UpdateAsync(user);
                if (result.Succeeded)
                {
                    TempData["SuccessMessage"] = "Perfil atualizado com sucesso!";
                    return RedirectToAction(nameof(Profile));
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(string.Empty, error.Description);
                }
            }

            // Se chegou aqui, algo falhou - recarregar os dados
            var currentUser = await _userManager.GetUserAsync(User);
            ViewBag.CategoriasExistentes = await _categoriaHelper.GetCategoriasExistentes();

            var logins = await _userManager.GetLoginsAsync(currentUser);
            ViewBag.IsGoogleAccount = logins.Any(l => l.LoginProvider == "Google");
            ViewBag.HasPassword = await _userManager.HasPasswordAsync(currentUser);

            ViewBag.IsPremium = currentUser.IsPremium;
            ViewBag.PremiumPlan = GetPremiumPlanName(currentUser);
            ViewBag.PremiumExpiryDate = currentUser.PremiumExpiryDate;
            ViewBag.AutoRenew = currentUser.AutoRenew;
            ViewBag.PremiumStatus = currentUser.PremiumStatus.ToString();

            model.FotoPerfilUrl = currentUser?.FotoPerfil;
            model.PortfolioFilePath = currentUser?.PortfolioFile;
            model.PortfolioFileName = currentUser?.PortfolioFileName;

            return View(model);
        }

        // GET: Account/ChangePassword
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> ChangePassword()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            var logins = await _userManager.GetLoginsAsync(user);
            bool isGoogleAccount = logins.Any(l => l.LoginProvider == "Google");
            bool hasPassword = await _userManager.HasPasswordAsync(user);

            ViewBag.IsGoogleAccount = isGoogleAccount;
            ViewBag.HasPassword = hasPassword;

            return View();
        }

        // POST: Account/ChangePassword - CORRIGIDO
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            var logins = await _userManager.GetLoginsAsync(user);
            bool isGoogleAccount = logins.Any(l => l.LoginProvider == "Google");
            bool hasPassword = await _userManager.HasPasswordAsync(user);

            if (isGoogleAccount && !hasPassword)
            {
                // Conta Google sem password - ADICIONAR PASSWORD
                if (string.IsNullOrEmpty(model.NewPassword))
                {
                    ModelState.AddModelError("NewPassword", "A nova palavra-passe é obrigatória.");
                    ViewBag.IsGoogleAccount = isGoogleAccount;
                    ViewBag.HasPassword = hasPassword;
                    return View(model);
                }

                if (model.NewPassword != model.ConfirmPassword)
                {
                    ModelState.AddModelError("ConfirmPassword", "As palavras-passe não coincidem.");
                    ViewBag.IsGoogleAccount = isGoogleAccount;
                    ViewBag.HasPassword = hasPassword;
                    return View(model);
                }

                var result = await _userManager.AddPasswordAsync(user, model.NewPassword);
                if (result.Succeeded)
                {
                    await _signInManager.RefreshSignInAsync(user);
                    TempData["SuccessMessage"] = "Palavra-passe adicionada com sucesso! Agora pode fazer login com email e password.";
                    return RedirectToAction(nameof(Profile));
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
            }
            else
            {
                // Conta normal - ALTERAR PASSWORD
                if (!ModelState.IsValid)
                {
                    ViewBag.IsGoogleAccount = isGoogleAccount;
                    ViewBag.HasPassword = hasPassword;
                    return View(model);
                }

                // CORREÇÃO: Verificar se CurrentPassword está preenchido
                if (string.IsNullOrEmpty(model.CurrentPassword))
                {
                    ModelState.AddModelError("CurrentPassword", "A palavra-passe atual é obrigatória.");
                    ViewBag.IsGoogleAccount = isGoogleAccount;
                    ViewBag.HasPassword = hasPassword;
                    return View(model);
                }

                var result = await _userManager.ChangePasswordAsync(
                    user, model.CurrentPassword, model.NewPassword);

                if (result.Succeeded)
                {
                    await _signInManager.RefreshSignInAsync(user);
                    TempData["SuccessMessage"] = "Palavra-passe alterada com sucesso!";
                    return RedirectToAction(nameof(Profile));
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }
            }

            ViewBag.IsGoogleAccount = isGoogleAccount;
            ViewBag.HasPassword = hasPassword;
            return View(model);
        }

        // GET: Account/ChangeEmail
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> ChangeEmail()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return NotFound();
            }

            var logins = await _userManager.GetLoginsAsync(user);
            ViewBag.IsGoogleAccount = logins.Any(l => l.LoginProvider == "Google");

            var model = new ChangeEmailViewModel
            {
                CurrentEmail = user.Email
            };

            return View(model);
        }

        // POST: Account/ChangeEmail - CORRIGIDO
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ChangeEmail(ChangeEmailViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return NotFound();
                }

                var logins = await _userManager.GetLoginsAsync(user);
                bool isGoogleAccount = logins.Any(l => l.LoginProvider == "Google");

                var existingUser = await _userManager.FindByEmailAsync(model.NewEmail);
                if (existingUser != null && existingUser.Id != user.Id)
                {
                    ModelState.AddModelError("NewEmail", "Este email já está em uso por outra conta.");
                    ViewBag.IsGoogleAccount = isGoogleAccount;
                    return View(model);
                }

                if (string.IsNullOrEmpty(model.NewEmail) || !new EmailAddressAttribute().IsValid(model.NewEmail))
                {
                    ModelState.AddModelError("NewEmail", "Email inválido.");
                    ViewBag.IsGoogleAccount = isGoogleAccount;
                    return View(model);
                }

                // CORREÇÃO: Gerar token de confirmação de email
                var token = await _userManager.GenerateChangeEmailTokenAsync(user, model.NewEmail);

                if (string.IsNullOrEmpty(token))
                {
                    ModelState.AddModelError(string.Empty, "Erro ao gerar token de confirmação.");
                    ViewBag.IsGoogleAccount = isGoogleAccount;
                    return View(model);
                }

                var result = await _userManager.ChangeEmailAsync(user, model.NewEmail, token);

                if (result.Succeeded)
                {
                    user.UserName = model.NewEmail;
                    var updateResult = await _userManager.UpdateAsync(user);

                    if (updateResult.Succeeded)
                    {
                        await _signInManager.RefreshSignInAsync(user);
                        TempData["SuccessMessage"] = "Email alterado com sucesso!";
                        return RedirectToAction(nameof(Profile));
                    }
                    else
                    {
                        foreach (var error in updateResult.Errors)
                        {
                            ModelState.AddModelError(string.Empty, error.Description);
                        }
                    }
                }
                else
                {
                    foreach (var error in result.Errors)
                    {
                        ModelState.AddModelError(string.Empty, error.Description);
                    }
                }

                ViewBag.IsGoogleAccount = isGoogleAccount;
            }

            var currentUser = await _userManager.GetUserAsync(User);
            if (currentUser != null)
            {
                var logins = await _userManager.GetLoginsAsync(currentUser);
                ViewBag.IsGoogleAccount = logins.Any(l => l.LoginProvider == "Google");
                model.CurrentEmail = currentUser.Email;
            }

            return View(model);
        }

        // GET: Account/ForgotPassword
        [HttpGet]
        [AllowAnonymous]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        // POST: Account/ForgotPassword - CORRIGIDO
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await _userManager.FindByEmailAsync(model.Email);

                if (user == null || !user.IsActive)
                {
                    TempData["SuccessMessage"] = "Se o email estiver registado, enviaremos um link de recuperação.";
                    return RedirectToAction(nameof(ForgotPassword));
                }

                var token = await _userManager.GeneratePasswordResetTokenAsync(user);

                if (string.IsNullOrEmpty(token))
                {
                    _logger.LogError("Falha ao gerar token de reset para {Email}", model.Email);
                    TempData["ErrorMessage"] = "Erro ao processar solicitação. Tente novamente.";
                    return View(model);
                }

                var callbackUrl = Url.Action("ResetPassword", "Account",
                    new { email = user.Email, token = token },
                    protocol: HttpContext.Request.Scheme);

                if (string.IsNullOrEmpty(callbackUrl))
                {
                    _logger.LogError("Falha ao gerar URL de callback");
                    TempData["ErrorMessage"] = "Erro ao processar solicitação.";
                    return View(model);
                }

                try
                {
                    _logger.LogInformation("Tentando enviar email de recuperação para {Email}", user.Email);

                    await _emailService.SendPasswordResetEmailAsync(user.Email, callbackUrl);

                    TempData["SuccessMessage"] = "Link de recuperação enviado para seu email. Verifique sua caixa de entrada.";
                    _logger.LogInformation("Email de recuperação enviado com sucesso para {Email}", user.Email);

                    return RedirectToAction(nameof(ForgotPassword));
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Erro ao enviar email de recuperação para {Email}", user.Email);

                    if (_environment.IsDevelopment())
                    {
                        TempData["InfoMessage"] = $"Link de recuperação (apenas para desenvolvimento): {callbackUrl}";
                    }
                    else
                    {
                        ModelState.AddModelError(string.Empty, "Erro ao enviar email. Tente novamente mais tarde.");
                    }
                }
            }

            return View(model);
        }

        // GET: Account/ResetPassword
        [HttpGet]
        [AllowAnonymous]
        public IActionResult ResetPassword(string email, string token)
        {
            if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(token))
            {
                TempData["ErrorMessage"] = "Link de recuperação inválido ou expirado.";
                return RedirectToAction(nameof(Login));
            }

            var model = new ResetPasswordViewModel
            {
                Email = email,
                Token = token
            };

            return View(model);
        }

        // POST: Account/ResetPassword - CORRIGIDO
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (string.IsNullOrEmpty(model.Email) || string.IsNullOrEmpty(model.Token))
            {
                TempData["ErrorMessage"] = "Dados inválidos para redefinição de password.";
                return RedirectToAction(nameof(Login));
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null || !user.IsActive)
            {
                TempData["ErrorMessage"] = "Utilizador não encontrado.";
                return RedirectToAction(nameof(Login));
            }

            var result = await _userManager.ResetPasswordAsync(user, model.Token, model.NewPassword);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Palavra-passe redefinida com sucesso! Agora pode fazer login com sua nova palavra-passe.";
                return RedirectToAction(nameof(Login));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return View(model);
        }

        // GET: Account/ViewPortfolio
        [HttpGet]
        [Authorize]
        public async Task<IActionResult> ViewPortfolio()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null || string.IsNullOrEmpty(user.PortfolioFile))
            {
                return NotFound();
            }

            var filePath = Path.Combine(_environment.WebRootPath, user.PortfolioFile.TrimStart('/'));

            if (!System.IO.File.Exists(filePath))
            {
                return NotFound();
            }

            var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
            return File(fileBytes, "application/pdf");
        }

        // POST: Account/DeleteAccount
        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteAccount([FromForm] DeleteAccountViewModel model)
        {
            _logger.LogInformation("=== INICIANDO PROCESSO DE ELIMINAÇÃO DE CONTA ===");

            try
            {
                var user = await _userManager.GetUserAsync(User);
                if (user == null)
                {
                    return Json(new { success = false, message = "Utilizador não encontrado." });
                }

                var logins = await _userManager.GetLoginsAsync(user);
                bool isGoogleAccount = logins.Any(l => l.LoginProvider == "Google");
                bool hasPassword = await _userManager.HasPasswordAsync(user);

                bool isPasswordValid = false;

                if (isGoogleAccount && !hasPassword)
                {
                    isPasswordValid = true;
                }
                else
                {
                    if (string.IsNullOrEmpty(model.Password))
                    {
                        return Json(new { success = false, message = "A palavra-passe é obrigatória." });
                    }
                    isPasswordValid = await _userManager.CheckPasswordAsync(user, model.Password);
                }

                if (!isPasswordValid)
                {
                    return Json(new { success = false, message = "Palavra-passe incorreta." });
                }

                if (!model.Confirmation)
                {
                    return Json(new { success = false, message = "Deve confirmar que compreende a eliminação da conta." });
                }

                var userId = user.Id;
                var userEmail = user.Email;

                await RemoverFicheirosUtilizador(user);

                var portfolioItems = await _context.PortfolioItems
                    .Where(p => p.ProfissionalId == userId)
                    .ToListAsync();

                foreach (var item in portfolioItems)
                {
                    await RemoverFicheirosPortfolio(item);
                }

                await _context.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = OFF;");

                try
                {
                    using var transaction = await _context.Database.BeginTransactionAsync();

                    var sqlAvaliacoes = "DELETE FROM Avaliacoes WHERE AvaliadorId = @p0 OR AvaliadoId = @p0";
                    await _context.Database.ExecuteSqlRawAsync(sqlAvaliacoes, userId);

                    var sqlFavoritos = "DELETE FROM Favoritos WHERE ClienteId = @p0 OR ProfissionalId = @p0";
                    await _context.Database.ExecuteSqlRawAsync(sqlFavoritos, userId);

                    var sqlDenuncias = "DELETE FROM Denuncias WHERE DenuncianteId = @p0 OR DenunciadoId = @p0";
                    await _context.Database.ExecuteSqlRawAsync(sqlDenuncias, userId);

                    var sqlTransacoes = "DELETE FROM PremiumTransactions WHERE UserId = @p0";
                    await _context.Database.ExecuteSqlRawAsync(sqlTransacoes, userId);

                    var sqlMensagens = "DELETE FROM Mensagens WHERE RemetenteId = @p0 OR DestinatarioId = @p0";
                    await _context.Database.ExecuteSqlRawAsync(sqlMensagens, userId);

                    var sqlPortfolio = "DELETE FROM PortfolioItems WHERE ProfissionalId = @p0";
                    await _context.Database.ExecuteSqlRawAsync(sqlPortfolio, userId);

                    var sqlServicosProfissionais = "DELETE FROM ServicosProfissionais WHERE ProfissionalId = @p0";
                    await _context.Database.ExecuteSqlRawAsync(sqlServicosProfissionais, userId);

                    var sqlServicosCliente = "UPDATE Servicos SET ClienteId = 'deleted_user' WHERE ClienteId = @p0";
                    await _context.Database.ExecuteSqlRawAsync(sqlServicosCliente, userId);

                    var sqlServicosProfissional = "UPDATE Servicos SET ProfissionalId = 'deleted_user' WHERE ProfissionalId = @p0";
                    await _context.Database.ExecuteSqlRawAsync(sqlServicosProfissional, userId);

                    var sqlLogins = "DELETE FROM AspNetUserLogins WHERE UserId = @p0";
                    await _context.Database.ExecuteSqlRawAsync(sqlLogins, userId);

                    var sqlRoles = "DELETE FROM AspNetUserRoles WHERE UserId = @p0";
                    await _context.Database.ExecuteSqlRawAsync(sqlRoles, userId);

                    var sqlClaims = "DELETE FROM AspNetUserClaims WHERE UserId = @p0";
                    await _context.Database.ExecuteSqlRawAsync(sqlClaims, userId);

                    var sqlTokens = "DELETE FROM AspNetUserTokens WHERE UserId = @p0";
                    await _context.Database.ExecuteSqlRawAsync(sqlTokens, userId);

                    var sqlUser = "DELETE FROM AspNetUsers WHERE Id = @p0";
                    var rowsAffected = await _context.Database.ExecuteSqlRawAsync(sqlUser, userId);

                    await transaction.CommitAsync();

                    await _context.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = ON;");

                    _logger.LogWarning("Conta eliminada permanentemente: {Email} (ID: {UserId})", userEmail, userId);

                    await _signInManager.SignOutAsync();
                    HttpContext.Session.Clear();

                    return Json(new
                    {
                        success = true,
                        message = "Sua conta foi eliminada permanentemente com sucesso.",
                        redirectUrl = Url.Action("Index", "Home")
                    });
                }
                catch (Exception ex)
                {
                    try
                    {
                        await _context.Database.ExecuteSqlRawAsync("PRAGMA foreign_keys = ON;");
                    }
                    catch { }

                    _logger.LogError(ex, "Erro durante eliminação da conta {UserId}", userId);
                    return Json(new { success = false, message = "Erro ao processar eliminação: " + ex.Message });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao eliminar conta");
                return Json(new { success = false, message = "Erro ao processar eliminação: " + ex.Message });
            }
        }

        private async Task RemoverFicheirosUtilizador(ApplicationUser user)
        {
            try
            {
                if (!string.IsNullOrEmpty(user.FotoPerfil))
                {
                    var fotoPath = Path.Combine(_environment.WebRootPath, user.FotoPerfil.TrimStart('/'));
                    if (System.IO.File.Exists(fotoPath))
                    {
                        System.IO.File.Delete(fotoPath);
                    }
                }

                if (!string.IsNullOrEmpty(user.PortfolioFile))
                {
                    var portfolioPath = Path.Combine(_environment.WebRootPath, user.PortfolioFile.TrimStart('/'));
                    if (System.IO.File.Exists(portfolioPath))
                    {
                        System.IO.File.Delete(portfolioPath);
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao remover ficheiros do utilizador {UserId}", user.Id);
            }
        }

        private async Task RemoverFicheirosPortfolio(PortfolioItem item)
        {
            try
            {
                if (!string.IsNullOrEmpty(item.ImagemUrl) && item.ImagemUrl.StartsWith("/uploads/"))
                {
                    var imgPath = Path.Combine(_environment.WebRootPath, item.ImagemUrl.TrimStart('/'));
                    if (System.IO.File.Exists(imgPath))
                    {
                        System.IO.File.Delete(imgPath);
                    }
                }

                if (!string.IsNullOrEmpty(item.LinkProjeto) && item.LinkProjeto.StartsWith("/uploads/"))
                {
                    var linkPath = Path.Combine(_environment.WebRootPath, item.LinkProjeto.TrimStart('/'));
                    if (System.IO.File.Exists(linkPath))
                    {
                        System.IO.File.Delete(linkPath);
                    }
                }

                if (!string.IsNullOrEmpty(item.MultiplosArquivos))
                {
                    try
                    {
                        var arquivos = JsonSerializer.Deserialize<List<string>>(item.MultiplosArquivos);
                        if (arquivos != null)
                        {
                            foreach (var arquivo in arquivos)
                            {
                                var filePath = Path.Combine(_environment.WebRootPath, arquivo.TrimStart('/'));
                                if (System.IO.File.Exists(filePath))
                                {
                                    System.IO.File.Delete(filePath);
                                }
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Erro ao remover arquivos múltiplos");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao remover ficheiros do portfólio");
            }
        }

        // GET: Account/GetCategorias
        [HttpGet]
        public async Task<IActionResult> GetCategorias()
        {
            var categorias = await _context.Users
                .Where(u => !string.IsNullOrEmpty(u.Categoria))
                .Select(u => u.Categoria)
                .Distinct()
                .OrderBy(c => c)
                .ToListAsync();

            return Json(categorias);
        }

        // POST: Account/ExternalLogin
        [HttpPost]
        [AllowAnonymous]
        [ValidateAntiForgeryToken]
        public IActionResult ExternalLogin(string provider, string returnUrl = null)
        {
            try
            {
                var redirectUrl = Url.Action("ExternalLoginCallback", "Account", new { ReturnUrl = returnUrl });
                var properties = _signInManager.ConfigureExternalAuthenticationProperties(provider, redirectUrl);
                return Challenge(properties, provider);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao iniciar login externo");
                TempData["ErrorMessage"] = "Erro ao iniciar autenticação com Google.";
                return RedirectToAction(nameof(Login));
            }
        }

        // GET: Account/ExternalLoginCallback
        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> ExternalLoginCallback(string returnUrl = null, string remoteError = null)
        {
            if (remoteError != null)
            {
                _logger.LogError("Erro do provedor externo: {Error}", remoteError);
                TempData["ErrorMessage"] = $"Erro do provedor de autenticação: {remoteError}";
                return RedirectToAction(nameof(Login));
            }

            var info = await _signInManager.GetExternalLoginInfoAsync();
            if (info == null)
            {
                TempData["ErrorMessage"] = "Não foi possível obter informações do provedor de autenticação.";
                return RedirectToAction(nameof(Login));
            }

            var result = await _signInManager.ExternalLoginSignInAsync(
                info.LoginProvider, info.ProviderKey, isPersistent: false, bypassTwoFactor: true);

            if (result.Succeeded)
            {
                HttpContext.Session.SetString("DashboardMode", "Cliente");
                TempData["SuccessMessage"] = "Login realizado com sucesso!";
                return RedirectToLocal(returnUrl);
            }

            return await CreateExternalUser(info, returnUrl);
        }

        private async Task<IActionResult> CreateExternalUser(ExternalLoginInfo info, string returnUrl)
        {
            var email = info.Principal.FindFirstValue(ClaimTypes.Email);
            var name = info.Principal.FindFirstValue(ClaimTypes.Name);

            if (string.IsNullOrEmpty(email))
            {
                TempData["ErrorMessage"] = "Não foi possível obter seu email do Google.";
                return RedirectToAction(nameof(Login));
            }

            var existingUser = await _userManager.FindByEmailAsync(email);
            if (existingUser != null)
            {
                if (!existingUser.IsActive)
                {
                    TempData["ErrorMessage"] = "Esta conta foi eliminada.";
                    return RedirectToAction(nameof(Login));
                }

                var addLoginResult = await _userManager.AddLoginAsync(existingUser, info);
                if (addLoginResult.Succeeded)
                {
                    await _signInManager.SignInAsync(existingUser, isPersistent: false);
                    TempData["SuccessMessage"] = "Login com Google adicionado!";
                    return RedirectToLocal(returnUrl);
                }
            }

            var user = new ApplicationUser
            {
                UserName = email,
                Email = email,
                Nome = name ?? email.Split('@')[0],
                Localizacao = "Portugal",
                IsActive = true,
                DataRegistro = DateTime.UtcNow
            };

            var createResult = await _userManager.CreateAsync(user);
            if (createResult.Succeeded)
            {
                await _userManager.AddLoginAsync(user, info);
                await _userManager.AddToRoleAsync(user, "Client");
                await _signInManager.SignInAsync(user, isPersistent: false);

                try
                {
                    await _emailService.SendWelcomeEmailAsync(user.Email, user.Nome);
                }
                catch { }

                HttpContext.Session.SetString("DashboardMode", "Cliente");
                TempData["SuccessMessage"] = "Conta criada com sucesso!";
                return RedirectToLocal(returnUrl);
            }

            TempData["ErrorMessage"] = "Erro ao criar conta.";
            return RedirectToAction(nameof(Login));
        }

        // GET: Account/SwitchLanguage
        [HttpGet]
        public IActionResult SwitchLanguage(string culture, string returnUrl)
        {
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1) }
            );

            return LocalRedirect(returnUrl);
        }

        // GET: Account/AccessDenied
        [HttpGet]
        public IActionResult AccessDenied()
        {
            return View();
        }

        private IActionResult RedirectToLocal(string returnUrl)
        {
            if (Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }
            return RedirectToAction("Index", "Dashboard");
        }

        private string GetPremiumPlanName(ApplicationUser user)
        {
            if (!user.IsPremium)
            {
                return "Gratuito";
            }

            try
            {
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
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Erro ao obter plano premium para usuário {UserId}", user.Id);
            }

            return user.PremiumStatus?.ToString() ?? "Premium";
        }
    }

    // Helper para categorias
    public class CategoriaHelper
    {
        private readonly AppDbContext _context;
        public CategoriaHelper(AppDbContext context) => _context = context;
        public async Task<List<string>> GetCategoriasExistentes() => await _context.Users
            .Where(u => !string.IsNullOrEmpty(u.Categoria))
            .Select(u => u.Categoria).Distinct().OrderBy(c => c).ToListAsync();
        public async Task AddCategoria(string categoria) => await Task.CompletedTask;
        public async Task<bool> CategoriaExiste(string categoria) => await _context.Users.AnyAsync(u => u.Categoria == categoria);
    }

    // ViewModels
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "O nome é obrigatório")]
        [Display(Name = "Nome")]
        [StringLength(100, ErrorMessage = "O nome não pode ter mais de 100 caracteres")]
        public string Nome { get; set; } = string.Empty;

        [Required(ErrorMessage = "O email é obrigatório")]
        [EmailAddress(ErrorMessage = "Email inválido")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Localização")]
        [StringLength(200, ErrorMessage = "A localização não pode ter mais de 200 caracteres")]
        public string? Localizacao { get; set; }

        [Required(ErrorMessage = "A palavra-passe é obrigatória")]
        [StringLength(100, ErrorMessage = "A palavra-passe deve ter entre {2} e {1} caracteres", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "Palavra-passe")]
        public string Password { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Confirmar palavra-passe")]
        [Compare("Password", ErrorMessage = "As palavras-passe não coincidem")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class LoginViewModel
    {
        [Required(ErrorMessage = "O email é obrigatório")]
        [EmailAddress(ErrorMessage = "Email inválido")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "A palavra-passe é obrigatória")]
        [DataType(DataType.Password)]
        [Display(Name = "Palavra-passe")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Lembrar-me")]
        public bool RememberMe { get; set; }
    }

    public class ProfileViewModel
    {
        [Required(ErrorMessage = "O nome é obrigatório")]
        [Display(Name = "Nome")]
        [StringLength(100, ErrorMessage = "O nome não pode ter mais de 100 caracteres")]
        public string Nome { get; set; } = string.Empty;

        [Required(ErrorMessage = "O email é obrigatório")]
        [EmailAddress(ErrorMessage = "Email inválido")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Display(Name = "Localização")]
        [StringLength(200, ErrorMessage = "A localização não pode ter mais de 200 caracteres")]
        public string? Localizacao { get; set; }

        [Display(Name = "Categoria Profissional")]
        [StringLength(100, ErrorMessage = "A categoria não pode ter mais de 100 caracteres")]
        public string? Categoria { get; set; }

        [Display(Name = "Especialidade")]
        [StringLength(200, ErrorMessage = "A especialidade não pode ter mais de 200 caracteres")]
        public string? Especialidade { get; set; }

        [Display(Name = "Preço Base (€/hora)")]
        [Range(0, 1000, ErrorMessage = "O preço deve estar entre 0 e 1000")]
        public decimal? PrecoBase { get; set; }

        [Display(Name = "Biografia")]
        [StringLength(2000, ErrorMessage = "A biografia não pode ter mais de 2000 caracteres")]
        public string? Bio { get; set; }

        [Display(Name = "Portfólio (PDF)")]
        [DataType(DataType.Upload)]
        public IFormFile? PortfolioFile { get; set; }
        public string? PortfolioFilePath { get; set; }
        public string? PortfolioFileName { get; set; }

        [Display(Name = "Foto de Perfil")]
        [DataType(DataType.Upload)]
        public IFormFile? FotoPerfil { get; set; }
        public string? FotoPerfilUrl { get; set; }
    }

    public class ChangePasswordViewModel
    {
        [DataType(DataType.Password)]
        [Display(Name = "Palavra-passe atual")]
        public string? CurrentPassword { get; set; }

        [Required(ErrorMessage = "A nova palavra-passe é obrigatória")]
        [StringLength(100, ErrorMessage = "A palavra-passe deve ter entre {2} e {1} caracteres", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "Nova palavra-passe")]
        public string NewPassword { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Confirmar nova palavra-passe")]
        [Compare("NewPassword", ErrorMessage = "As palavras-passe não coincidem")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class ChangeEmailViewModel
    {
        [Required(ErrorMessage = "O email atual é obrigatório")]
        [EmailAddress(ErrorMessage = "Email inválido")]
        [Display(Name = "Email Atual")]
        public string CurrentEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "O novo email é obrigatório")]
        [EmailAddress(ErrorMessage = "Email inválido")]
        [Display(Name = "Novo Email")]
        public string NewEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirme o novo email")]
        [EmailAddress(ErrorMessage = "Email inválido")]
        [Display(Name = "Confirmar Novo Email")]
        [Compare("NewEmail", ErrorMessage = "Os emails não coincidem")]
        public string ConfirmNewEmail { get; set; } = string.Empty;
    }

    public class ForgotPasswordViewModel
    {
        [Required(ErrorMessage = "O email é obrigatório")]
        [EmailAddress(ErrorMessage = "Email inválido")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;
    }

    public class ResetPasswordViewModel
    {
        [Required(ErrorMessage = "O email é obrigatório")]
        [EmailAddress(ErrorMessage = "Email inválido")]
        [Display(Name = "Email")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "A nova palavra-passe é obrigatória")]
        [StringLength(100, ErrorMessage = "A palavra-passe deve ter entre {2} e {1} caracteres", MinimumLength = 6)]
        [DataType(DataType.Password)]
        [Display(Name = "Nova palavra-passe")]
        public string NewPassword { get; set; } = string.Empty;

        [DataType(DataType.Password)]
        [Display(Name = "Confirmar palavra-passe")]
        [Compare("NewPassword", ErrorMessage = "As palavras-passe não coincidem")]
        public string ConfirmPassword { get; set; } = string.Empty;

        [Required]
        public string Token { get; set; } = string.Empty;
    }

    public class DeleteAccountViewModel
    {
        [Required(ErrorMessage = "A palavra-passe é obrigatória")]
        [DataType(DataType.Password)]
        [Display(Name = "Palavra-passe")]
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Confirmo que compreendo que esta ação é irreversível")]
        [Range(typeof(bool), "true", "true", ErrorMessage = "Deve confirmar que compreende")]
        public bool Confirmation { get; set; }
    }
}