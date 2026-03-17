using EDSG.Data;
using EDSG.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text.Json;

namespace EDSG.Controllers {
    [Authorize]
    [Route("api/[controller]")]
    public class PortfolioController : Controller {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<PortfolioController> _logger;

        public PortfolioController(
            AppDbContext context,
            IWebHostEnvironment environment,
            ILogger<PortfolioController> logger) {
            _context = context;
            _environment = environment;
            _logger = logger;
        }

        // GET: api/portfolio/meus-itens - CORRIGIDO
        [HttpGet("meus-itens")]
        public async Task<IActionResult> GetMeusItens() {
            try {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                var items = await _context.PortfolioItems
                    .Where(p => p.ProfissionalId == userId)
                    .OrderByDescending(p => p.IsFeatured)
                    .ThenByDescending(p => p.DataProjeto ?? p.DataCriacao)
                    .ToListAsync();

                var result = items.Select(p => new {
                    p.Id,
                    p.Titulo,
                    p.Descricao,
                    p.ImagemUrl,
                    p.LinkProjeto,
                    Tipo = p.Tipo.ToString(),
                    p.IsFeatured,
                    DataProjeto = p.DataProjeto?.ToString("yyyy-MM-dd"),
                    DataCriacao = p.DataCriacao.ToString("yyyy-MM-dd"),
                    Visualizacoes = 0,
                    MultiplosArquivos = !string.IsNullOrEmpty(p.MultiplosArquivos)
                        ? JsonSerializer.Deserialize<List<string>>(p.MultiplosArquivos)
                        : new List<string>()
                }).ToList();

                return Json(result);
            } catch (Exception ex) {
                _logger.LogError(ex, "Erro ao carregar itens");
                return Json(new { error = "Erro ao carregar itens" });
            }
        }

        // GET: api/portfolio/profissional/{id}
        [HttpGet("profissional/{id}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetPortfolioProfissional(string id) {
            try {
                var items = await _context.PortfolioItems
                    .Where(p => p.ProfissionalId == id && p.IsAtivo)
                    .OrderByDescending(p => p.IsFeatured)
                    .ThenByDescending(p => p.DataProjeto ?? p.DataCriacao)
                    .ToListAsync();

                var result = items.Select(p => new {
                    p.Id,
                    p.Titulo,
                    p.Descricao,
                    p.ImagemUrl,
                    p.LinkProjeto,
                    Tipo = p.Tipo.ToString(),
                    p.IsFeatured,
                    DataProjeto = p.DataProjeto?.ToString("yyyy-MM-dd"),
                    DataCriacao = p.DataCriacao.ToString("yyyy-MM-dd"),
                    Visualizacoes = 0,
                    MultiplosArquivos = !string.IsNullOrEmpty(p.MultiplosArquivos)
                        ? JsonSerializer.Deserialize<List<string>>(p.MultiplosArquivos)
                        : new List<string>()
                }).ToList();

                return Json(result);
            } catch (Exception ex) {
                _logger.LogError(ex, "Erro ao carregar portfólio do profissional");
                return Json(new { error = "Erro ao carregar portfólio" });
            }
        }

        // POST: api/portfolio/adicionar - CORRIGIDO
        [HttpPost("adicionar")]
        public async Task<IActionResult> AdicionarItem([FromForm] PortfolioItemViewModel model) {
            try {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                if (string.IsNullOrWhiteSpace(model.Titulo)) {
                    return Json(new { success = false, message = "O título é obrigatório." });
                }

                string imagemUrl = null;
                string linkProjeto = null;
                List<string> multiplosArquivos = new List<string>();

                // Log para debug
                Console.WriteLine($"Tipo recebido: {model.Tipo}");
                Console.WriteLine($"ImagemFiles count: {model.ImagemFiles?.Count ?? 0}");
                Console.WriteLine($"VideoFiles count: {model.VideoFiles?.Count ?? 0}");
                Console.WriteLine($"PdfFile: {(model.PdfFile != null ? "Sim" : "Não")}");
                Console.WriteLine($"LinkProjeto: {model.LinkProjeto}");

                switch (model.Tipo) {
                    case 0: // Imagem
                    if (model.ImagemFiles != null && model.ImagemFiles.Count > 0) {
                        if (model.ImagemFiles.Count > 5) {
                            return Json(new { success = false, message = "Máximo de 5 imagens permitido." });
                        }

                        foreach (var file in model.ImagemFiles) {
                            if (file.Length > 0) {
                                var url = await SalvarArquivo(file, "imagem");
                                multiplosArquivos.Add(url);
                                Console.WriteLine($"Imagem salva: {url}");
                            }
                        }

                        imagemUrl = multiplosArquivos.FirstOrDefault();
                    }
                    break;

                    case 1: // Vídeo
                    if (model.VideoFiles != null && model.VideoFiles.Count > 0) {
                        if (model.VideoFiles.Count > 5) {
                            return Json(new { success = false, message = "Máximo de 5 vídeos permitido." });
                        }

                        foreach (var file in model.VideoFiles) {
                            if (file.Length > 0) {
                                var url = await SalvarArquivo(file, "video");
                                multiplosArquivos.Add(url);
                                Console.WriteLine($"Vídeo salvo: {url}");
                            }
                        }

                        linkProjeto = multiplosArquivos.FirstOrDefault();
                    }
                    break;

                    case 2: // Link
                    if (!string.IsNullOrEmpty(model.LinkProjeto)) {
                        linkProjeto = model.LinkProjeto;
                        Console.WriteLine($"Link salvo: {linkProjeto}");
                    } else {
                        return Json(new { success = false, message = "O link é obrigatório para este tipo." });
                    }
                    break;

                    case 3: // PDF
                    if (model.PdfFile != null && model.PdfFile.Length > 0) {
                        var extension = Path.GetExtension(model.PdfFile.FileName).ToLowerInvariant();
                        if (extension == ".pdf") {
                            linkProjeto = await SalvarArquivo(model.PdfFile, "pdf");
                            Console.WriteLine($"PDF salvo: {linkProjeto}");
                        } else {
                            return Json(new { success = false, message = "O arquivo deve ser um PDF." });
                        }
                    } else {
                        return Json(new { success = false, message = "O arquivo PDF é obrigatório." });
                    }
                    break;
                }

                // Validar se pelo menos um arquivo foi enviado para tipos que exigem
                if ((model.Tipo == 0 || model.Tipo == 1) && multiplosArquivos.Count == 0) {
                    return Json(new { success = false, message = "Pelo menos um arquivo é obrigatório." });
                }

                TipoPortfolio tipoEnum = model.Tipo switch {
                    0 => TipoPortfolio.Imagem,
                    1 => TipoPortfolio.Video,
                    2 => TipoPortfolio.Link,
                    3 => TipoPortfolio.Pdf,
                    _ => TipoPortfolio.Imagem
                };

                var portfolioItem = new PortfolioItem {
                    ProfissionalId = userId,
                    Titulo = model.Titulo,
                    Descricao = string.IsNullOrEmpty(model.Descricao) ? null : model.Descricao,
                    ImagemUrl = imagemUrl,
                    LinkProjeto = linkProjeto,
                    MultiplosArquivos = multiplosArquivos.Any() ? JsonSerializer.Serialize(multiplosArquivos) : null,
                    Tipo = tipoEnum,
                    IsFeatured = model.IsFeatured,
                    DataProjeto = model.DataProjeto,
                    DataCriacao = DateTime.UtcNow,
                    IsAtivo = true,
                    Ordem = 0,
                    ServicoProfissionalId = null
                };

                _context.PortfolioItems.Add(portfolioItem);
                await _context.SaveChangesAsync();

                return Json(new {
                    success = true,
                    message = "Item adicionado com sucesso!",
                    item = new {
                        portfolioItem.Id,
                        portfolioItem.Titulo,
                        portfolioItem.Descricao,
                        portfolioItem.ImagemUrl,
                        portfolioItem.LinkProjeto,
                        MultiplosArquivos = multiplosArquivos,
                        Tipo = portfolioItem.Tipo.ToString(),
                        portfolioItem.IsFeatured,
                        DataProjeto = portfolioItem.DataProjeto?.ToString("yyyy-MM-dd"),
                        DataCriacao = portfolioItem.DataCriacao.ToString("yyyy-MM-dd"),
                        Visualizacoes = 0
                    }
                });
            } catch (Exception ex) {
                _logger.LogError(ex, "Erro ao adicionar item");
                return Json(new { success = false, message = "Erro ao adicionar item: " + ex.Message });
            }
        }

        // PUT: api/portfolio/editar/{id} - CORRIGIDO
        [HttpPut("editar/{id}")]
        public async Task<IActionResult> EditarItem(int id, [FromForm] PortfolioItemViewModel model) {
            try {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                var item = await _context.PortfolioItems
                    .FirstOrDefaultAsync(p => p.Id == id && p.ProfissionalId == userId);

                if (item == null) {
                    return Json(new { success = false, message = "Item não encontrado." });
                }

                Console.WriteLine($"Editando item {id}");
                Console.WriteLine($"Tipo atual no banco: {item.Tipo}");
                Console.WriteLine($"Tipo recebido: {model.Tipo}");

                if (string.IsNullOrWhiteSpace(model.Titulo)) {
                    return Json(new { success = false, message = "O título é obrigatório." });
                }

                TipoPortfolio tipoEnum = model.Tipo switch {
                    0 => TipoPortfolio.Imagem,
                    1 => TipoPortfolio.Video,
                    2 => TipoPortfolio.Link,
                    3 => TipoPortfolio.Pdf,
                    _ => TipoPortfolio.Imagem
                };

                // Guardar arquivos existentes que não foram removidos
                List<string> arquivosAtuais = new List<string>();
                if (!string.IsNullOrEmpty(item.MultiplosArquivos)) {
                    arquivosAtuais = JsonSerializer.Deserialize<List<string>>(item.MultiplosArquivos) ?? new List<string>();
                }

                // Remover arquivos marcados para exclusão
                if (model.ArquivosRemovidos != null && model.ArquivosRemovidos.Any()) {
                    foreach (var url in model.ArquivosRemovidos) {
                        await RemoverArquivoAntigo(url);
                        arquivosAtuais.Remove(url);
                        Console.WriteLine($"Arquivo removido: {url}");
                    }
                }

                List<string> novosArquivos = new List<string>();

                switch (model.Tipo) {
                    case 0: // Imagem
                    if (model.ImagemFiles != null && model.ImagemFiles.Count > 0) {
                        if (arquivosAtuais.Count + model.ImagemFiles.Count > 5) {
                            return Json(new { success = false, message = "Máximo de 5 imagens permitido." });
                        }

                        foreach (var file in model.ImagemFiles) {
                            if (file.Length > 0) {
                                var url = await SalvarArquivo(file, "imagem");
                                novosArquivos.Add(url);
                                Console.WriteLine($"Nova imagem: {url}");
                            }
                        }
                    }

                    arquivosAtuais.AddRange(novosArquivos);
                    item.ImagemUrl = arquivosAtuais.FirstOrDefault();
                    item.LinkProjeto = null;
                    break;

                    case 1: // Vídeo
                    if (model.VideoFiles != null && model.VideoFiles.Count > 0) {
                        if (arquivosAtuais.Count + model.VideoFiles.Count > 5) {
                            return Json(new { success = false, message = "Máximo de 5 vídeos permitido." });
                        }

                        foreach (var file in model.VideoFiles) {
                            if (file.Length > 0) {
                                var url = await SalvarArquivo(file, "video");
                                novosArquivos.Add(url);
                                Console.WriteLine($"Novo vídeo: {url}");
                            }
                        }
                    }

                    arquivosAtuais.AddRange(novosArquivos);
                    item.LinkProjeto = arquivosAtuais.FirstOrDefault();
                    item.ImagemUrl = null;
                    break;

                    case 2: // Link
                    if (!string.IsNullOrEmpty(model.LinkProjeto)) {
                        item.LinkProjeto = model.LinkProjeto;
                        item.ImagemUrl = null;
                        arquivosAtuais.Clear();
                        Console.WriteLine($"Link atualizado: {model.LinkProjeto}");
                    }
                    break;

                    case 3: // PDF
                    if (model.PdfFile != null && model.PdfFile.Length > 0) {
                        var extension = Path.GetExtension(model.PdfFile.FileName).ToLowerInvariant();
                        if (extension == ".pdf") {
                            await RemoverArquivoAntigo(item.LinkProjeto);
                            var url = await SalvarArquivo(model.PdfFile, "pdf");
                            item.LinkProjeto = url;
                            item.ImagemUrl = null;
                            arquivosAtuais.Clear();
                            Console.WriteLine($"PDF atualizado: {url}");
                        } else {
                            return Json(new { success = false, message = "O arquivo deve ser um PDF." });
                        }
                    }
                    break;
                }

                // Atualizar campos
                item.Titulo = model.Titulo;
                item.Descricao = string.IsNullOrEmpty(model.Descricao) ? null : model.Descricao;
                item.Tipo = tipoEnum;
                item.IsFeatured = model.IsFeatured;
                item.DataProjeto = model.DataProjeto;
                item.MultiplosArquivos = arquivosAtuais.Any() ? JsonSerializer.Serialize(arquivosAtuais) : null;

                await _context.SaveChangesAsync();

                return Json(new {
                    success = true,
                    message = "Item atualizado com sucesso!",
                    item = new {
                        item.Id,
                        item.Titulo,
                        item.Descricao,
                        item.ImagemUrl,
                        item.LinkProjeto,
                        MultiplosArquivos = arquivosAtuais,
                        Tipo = item.Tipo.ToString(),
                        item.IsFeatured,
                        DataProjeto = item.DataProjeto?.ToString("yyyy-MM-dd"),
                        DataCriacao = item.DataCriacao.ToString("yyyy-MM-dd"),
                        Visualizacoes = 0
                    }
                });
            } catch (Exception ex) {
                _logger.LogError(ex, "Erro ao editar item");
                return Json(new { success = false, message = "Erro ao editar item: " + ex.Message });
            }
        }

        // DELETE: api/portfolio/remover/{id}
        [HttpDelete("remover/{id}")]
        public async Task<IActionResult> RemoverItem(int id) {
            try {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                var item = await _context.PortfolioItems
                    .FirstOrDefaultAsync(p => p.Id == id && p.ProfissionalId == userId);

                if (item == null) {
                    return Json(new { success = false, message = "Item não encontrado." });
                }

                await RemoverArquivoAntigo(item.ImagemUrl);
                await RemoverArquivoAntigo(item.LinkProjeto);

                if (!string.IsNullOrEmpty(item.MultiplosArquivos)) {
                    var multiplos = JsonSerializer.Deserialize<List<string>>(item.MultiplosArquivos);
                    foreach (var url in multiplos) {
                        await RemoverArquivoAntigo(url);
                    }
                }

                _context.PortfolioItems.Remove(item);
                await _context.SaveChangesAsync();

                return Json(new { success = true, message = "Item removido com sucesso!" });
            } catch (Exception ex) {
                _logger.LogError(ex, "Erro ao remover item");
                return Json(new { success = false, message = "Erro ao remover item: " + ex.Message });
            }
        }

        // POST: api/portfolio/toggle-featured/{id}
        [HttpPost("toggle-featured/{id}")]
        public async Task<IActionResult> ToggleFeatured(int id) {
            try {
                var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

                var item = await _context.PortfolioItems
                    .FirstOrDefaultAsync(p => p.Id == id && p.ProfissionalId == userId);

                if (item == null) {
                    return Json(new { success = false, message = "Item não encontrado." });
                }

                item.IsFeatured = !item.IsFeatured;
                await _context.SaveChangesAsync();

                return Json(new {
                    success = true,
                    message = item.IsFeatured ? "Item destacado!" : "Destaque removido!",
                    isFeatured = item.IsFeatured
                });
            } catch (Exception ex) {
                _logger.LogError(ex, "Erro ao alternar destaque");
                return Json(new { success = false, message = "Erro ao alternar destaque: " + ex.Message });
            }
        }

        private async Task<string> SalvarArquivo(IFormFile arquivo, string tipo = "imagem") {
            var allowedExtensions = tipo switch {
                "video" => new[] { ".mp4", ".webm", ".avi", ".mov", ".mkv" },
                "pdf" => new[] { ".pdf" },
                _ => new[] { ".jpg", ".jpeg", ".png", ".gif", ".webp" }
            };

            var fileExtension = Path.GetExtension(arquivo.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(fileExtension)) {
                throw new Exception($"Formato de arquivo não permitido para {tipo}. Permitidos: {string.Join(", ", allowedExtensions)}");
            }

            var maxSize = tipo switch {
                "video" => 50 * 1024 * 1024,
                "pdf" => 10 * 1024 * 1024,
                _ => 5 * 1024 * 1024
            };

            if (arquivo.Length > maxSize) {
                throw new Exception($"Arquivo muito grande. Máximo {maxSize / (1024 * 1024)}MB.");
            }

            var subpasta = tipo switch {
                "video" => "videos",
                "pdf" => "pdfs",
                _ => "imagens"
            };

            var uploadsFolder = Path.Combine(_environment.WebRootPath, "uploads", "portfolio", subpasta);
            if (!Directory.Exists(uploadsFolder)) {
                Directory.CreateDirectory(uploadsFolder);
            }

            var uniqueFileName = $"{Guid.NewGuid()}_{Path.GetFileName(arquivo.FileName)}";
            var filePath = Path.Combine(uploadsFolder, uniqueFileName);

            using (var stream = new FileStream(filePath, FileMode.Create)) {
                await arquivo.CopyToAsync(stream);
            }

            var url = $"/uploads/portfolio/{subpasta}/{uniqueFileName}";
            Console.WriteLine($"Arquivo salvo em: {url}");
            return url;
        }

        private async Task RemoverArquivoAntigo(string fileUrl) {
            if (!string.IsNullOrEmpty(fileUrl) && fileUrl.StartsWith("/uploads/")) {
                var filePath = Path.Combine(_environment.WebRootPath, fileUrl.TrimStart('/'));
                if (System.IO.File.Exists(filePath)) {
                    System.IO.File.Delete(filePath);
                    Console.WriteLine($"Arquivo removido: {filePath}");
                }
            }
            await Task.CompletedTask;
        }
    }

    public class PortfolioItemViewModel {
        public int Id { get; set; }
        public string Titulo { get; set; }
        public string? Descricao { get; set; }
        public List<IFormFile>? ImagemFiles { get; set; }
        public List<IFormFile>? VideoFiles { get; set; }
        public IFormFile? PdfFile { get; set; }
        public string? LinkProjeto { get; set; }
        public int Tipo { get; set; }
        public bool IsFeatured { get; set; }
        public DateTime? DataProjeto { get; set; }
        public List<string>? ArquivosRemovidos { get; set; }
    }
}