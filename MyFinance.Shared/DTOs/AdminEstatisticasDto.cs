namespace MyFinance.Shared.DTOs
{
    /// <summary>
    /// Estatísticas agregadas de usuários para a área administrativa.
    /// PRIVACIDADE: este DTO carrega SOMENTE contagens. Nunca adicionar
    /// nome, e-mail, documento, telefone ou qualquer dado de um usuário
    /// específico — nem lista de usuários.
    /// </summary>
    public class AdminEstatisticasDto
    {
        public int TotalUsuarios { get; set; }
        public int UsuariosHabilitados { get; set; }
        public int AtivosUltimos7Dias { get; set; }
        public int AtivosUltimos30Dias { get; set; }
        public int AtivosUltimos90Dias { get; set; }
        public int NovosCadastrosUltimos30Dias { get; set; }
        public Dictionary<string, int> UsuariosPorPlano { get; set; } = new();
    }
}
