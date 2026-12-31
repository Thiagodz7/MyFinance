namespace MyFinance.Shared.DTOs
{
    /// <summary>
    /// Um usuário cadastrado, para a lista da área administrativa
    /// (Sistema). PRIVACIDADE: carrega SOMENTE os cinco campos
    /// cadastrais aprovados pelo dono do sistema — e-mail, último
    /// acesso, plano, data de cadastro e se a conta está habilitada.
    /// Nunca adicionar nome, documento, telefone ou qualquer dado
    /// financeiro (contas, lançamentos, valores, saldos).
    /// </summary>
    public class AdminUsuarioDto
    {
        public string Email { get; set; } = string.Empty;
        public DateTime? UltimoAcessoEm { get; set; }
        public string PlanoAtual { get; set; } = "Free";
        public DateTime CriadoEm { get; set; }
        public bool Habilitado { get; set; }
    }
}
