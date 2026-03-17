using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EDSG.Models {
    public class DenunciarProfissionalViewModel {
        [Required]
        public string ProfissionalId { get; set; }

        public string? ProfissionalNome { get; set; }

        public string? ProfissionalFoto { get; set; }

        [Required(ErrorMessage = "Selecione o tipo de denúncia")]
        [Display(Name = "Tipo de Denúncia")]
        public TipoDenuncia Tipo { get; set; }

        [Required(ErrorMessage = "A descrição é obrigatória")]
        [StringLength(1000, ErrorMessage = "A descrição não pode ter mais de 1000 caracteres")]
        [MinLength(20, ErrorMessage = "A descrição deve ter pelo menos 20 caracteres")]
        [Display(Name = "Descrição")]
        public string Descricao { get; set; }

        [Display(Name = "Serviço Relacionado (opcional)")]
        public int? ServicoId { get; set; }

        public List<SelectListItem> TiposDenuncia { get; set; } = new List<SelectListItem>();
    }
}