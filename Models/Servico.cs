using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EDSG.Models {
    public enum EstadoServico {
        Pendente,           // Cliente solicitou, aguardando resposta do profissional
        Aceite,             // Profissional aceitou, aguardando início
        Recusado,           // Profissional recusou
        EmProgresso,        // Profissional iniciou o trabalho
        AguardandoConfirmacao, // Profissional concluiu, aguardando confirmação do cliente
        Concluido,          // Cliente confirmou conclusão
        Cancelado           // Cancelado por qualquer das partes
    }

    public class Servico {
        [Key]
        public int Id { get; set; }

        [Required]
        public string ClienteId { get; set; }

        [Required]
        public string ProfissionalId { get; set; }

        [Required]
        [StringLength(200, ErrorMessage = "O título não pode ter mais de 200 caracteres")]
        [Display(Name = "Título")]
        public string Titulo { get; set; }

        [Required]
        [StringLength(2000, ErrorMessage = "A descrição não pode ter mais de 2000 caracteres")]
        [Display(Name = "Descrição")]
        public string Descricao { get; set; }

        [Display(Name = "Categoria")]
        [StringLength(100)]
        public string? Categoria { get; set; }

        [Display(Name = "Localização")]
        [StringLength(200)]
        public string? Localizacao { get; set; }

        [Display(Name = "Preço Acordado")]
        [Range(0, 10000, ErrorMessage = "O preço deve estar entre 0 e 10000")]
        [Column(TypeName = "decimal(18,2)")]
        public decimal PrecoAcordado { get; set; }

        [Display(Name = "Estado")]
        public EstadoServico Estado { get; set; } = EstadoServico.Pendente;

        // Datas importantes
        [Display(Name = "Data de Solicitação")]
        public DateTime DataSolicitacao { get; set; } = DateTime.UtcNow;

        [Display(Name = "Data de Aceitação")]
        public DateTime? DataAceitacao { get; set; }

        [Display(Name = "Data de Início")]
        public DateTime? DataInicio { get; set; }

        [Display(Name = "Data de Conclusão pelo Profissional")]
        public DateTime? DataConclusaoProfissional { get; set; }

        [Display(Name = "Data de Confirmação pelo Cliente")]
        public DateTime? DataConfirmacaoCliente { get; set; }

        [Display(Name = "Data de Conclusão Final")]
        public DateTime? DataConclusaoFinal { get; set; }

        [Display(Name = "Data de Cancelamento")]
        public DateTime? DataCancelamento { get; set; }

        // Campos para justificativas
        [Display(Name = "Motivo de Cancelamento/Recusa")]
        [StringLength(500)]
        public string? Motivo { get; set; }

        [Display(Name = "Observações do Profissional")]
        [StringLength(1000)]
        public string? ObservacoesProfissional { get; set; }

        [Display(Name = "Observações do Cliente")]
        [StringLength(1000)]
        public string? ObservacoesCliente { get; set; }

        // Avaliação (opcional)
        [Display(Name = "Nota do Cliente")]
        [Range(1, 5, ErrorMessage = "A nota deve ser entre 1 e 5")]
        public int? NotaCliente { get; set; }

        [Display(Name = "Comentário do Cliente")]
        [StringLength(1000)]
        public string? ComentarioCliente { get; set; }

        [Display(Name = "Data da Avaliação")]
        public DateTime? DataAvaliacao { get; set; }

        // Resposta do profissional à avaliação
        [Display(Name = "Resposta do Profissional")]
        [StringLength(1000)]
        public string? RespostaProfissional { get; set; }

        [Display(Name = "Data da Resposta")]
        public DateTime? DataResposta { get; set; }

        [Display(Name = "Última Atualização")]
        public DateTime? UltimaAtualizacao { get; set; }
        // Navigation properties
        [ForeignKey("ClienteId")]
        public virtual ApplicationUser Cliente { get; set; }

        [ForeignKey("ProfissionalId")]
        public virtual ApplicationUser Profissional { get; set; }

        public virtual Avaliacao? Avaliacao { get; set; }

        // Métodos de extensão
        [NotMapped]
        public bool PodeSerAvaliado => Estado == EstadoServico.Concluido && NotaCliente == null;

        [NotMapped]
        public bool PodeCancelar => Estado == EstadoServico.Pendente ||
                                     Estado == EstadoServico.Aceite ||
                                     Estado == EstadoServico.EmProgresso;

        [NotMapped]
        public bool PodeIniciar => Estado == EstadoServico.Aceite;

        [NotMapped]
        public bool PodeConcluirProfissional => Estado == EstadoServico.EmProgresso;

        [NotMapped]
        public bool PodeConfirmarCliente => Estado == EstadoServico.AguardandoConfirmacao;

        // Propriedades de compatibilidade (para não quebrar código antigo)
        [NotMapped]
        [Obsolete("Use DataSolicitacao em vez de DataPedido")]
        public DateTime DataPedido {
            get => DataSolicitacao;
            set => DataSolicitacao = value;
        }

        [NotMapped]
        [Obsolete("Use DataConclusaoFinal em vez de DataConclusao")]
        public DateTime? DataConclusao {
            get => DataConclusaoFinal;
            set => DataConclusaoFinal = value;
        }
    }
}