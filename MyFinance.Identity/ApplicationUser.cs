using Microsoft.AspNetCore.Identity;
using MyFinance.Shared.Enums;

namespace MyFinance.Identity
{
    public class ApplicationUser : IdentityUser
    {
        public string NomeCompleto { get; set; } = string.Empty;

        public string CNPJ { get; set; } = string.Empty;

        public string CPF { get; set; } = string.Empty;

        public DateTime DataNascimento { get; set; }

        public bool Ativo { get; set; } = true;

        // --- CAMPOS DE ATIVIDADE (estatísticas agregadas do Admin) ---
        // CriadoEm é setado no cadastro; UltimoAcessoEm no login e, com
        // throttle de 6h, em requisições autenticadas. Nenhum dos dois é
        // exposto por usuário: só alimentam contagens agregadas.
        public DateTime CriadoEm { get; set; } = DateTime.UtcNow;
        public DateTime? UltimoAcessoEm { get; set; }

        // --- CAMPOS DE INSIGHTS E SAAS ---
        public TipoOcupacao Ocupacao { get; set; } = TipoOcupacao.NaoInformado;
        public decimal? TetoGastosMensal { get; set; }
        public string PlanoAtual { get; set; } = "Free";
        public string TokenAssinatura { get; set; } = string.Empty;

        // --- NOVOS CAMPOS DE NOTIFICAÇÃO ---
        public bool NotificarEmail { get; set; }
        public bool NotificarTelefone { get; set; }
        public bool NotificarPush { get; set; }
        public bool NotificarWhatsapp { get; set; }
    }
}
