using System.ComponentModel.DataAnnotations;

namespace EDSG.Models {
    public class PortfolioItemViewModel
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "O título é obrigatório")]
        [StringLength(200, ErrorMessage = "O título não pode ter mais de 200 caracteres")]
        [Display(Name = "Título")]
        public string Titulo { get; set; }

        [StringLength(1000, ErrorMessage = "A descrição não pode ter mais de 1000 caracteres")]
        [Display(Name = "Descrição")]
        public string? Descricao { get; set; }

        // Para múltiplos uploads de imagem
        [Display(Name = "Upload de Imagens")]
        public List<IFormFile>? ImagemFiles { get; set; }

        // Para múltiplos uploads de vídeo
        [Display(Name = "Upload de Vídeos")]
        public List<IFormFile>? VideoFiles { get; set; }

        // Para upload único de PDF
        [Display(Name = "Upload de PDF")]
        public IFormFile? PdfFile { get; set; }

        // Para URL externa (apenas link)
        [Url(ErrorMessage = "URL inválida")]
        [Display(Name = "Link do Projeto")]
        public string? LinkProjeto { get; set; }

        [Required(ErrorMessage = "O tipo é obrigatório")]
        [Display(Name = "Tipo de Conteúdo")]
        public int Tipo { get; set; }

        [Display(Name = "Destacar este trabalho")]
        public bool IsFeatured { get; set; }

        [DataType(DataType.Date)]
        [Display(Name = "Data do Projeto")]
        public DateTime? DataProjeto { get; set; }
    }
}