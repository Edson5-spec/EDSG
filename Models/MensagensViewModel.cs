using System.Collections.Generic;

namespace EDSG.Models {
    public class MensagensViewModel {
        public string UsuarioId { get; set; }
        public string ConversaAtualId { get; set; }
        public List<ConversaResumo> Conversas { get; set; }
        public List<Mensagem> MensagensConversa { get; set; }

        // Propriedades para Nova Conversa
        public bool MostrarApenasFavoritos { get; set; }
        public List<ApplicationUser> UsuariosFavoritos { get; set; }
        public List<ApplicationUser> OutrosUsuarios { get; set; }
    }
}