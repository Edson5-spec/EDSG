using System;

namespace EDSG.Models {
    public class ConversaResumo {
        public string OutroUsuarioId { get; set; }
        public ApplicationUser OutroUsuario { get; set; }
        public Mensagem UltimaMensagem { get; set; }
        public int MensagensNaoLidas { get; set; }
        public bool IsFavorito { get; set; }
    }
}