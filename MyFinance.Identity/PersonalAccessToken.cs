namespace MyFinance.Identity
{
    /// <summary>
    /// Token pessoal de acesso somente leitura. Apenas o hash do token é persistido;
    /// o valor em texto puro é exibido uma única vez ao dono no momento da criação.
    /// </summary>
    public class PersonalAccessToken
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string UserId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string TokenHash { get; set; } = string.Empty;
        public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
        public DateTime ExpiresAtUtc { get; set; }
        public DateTime? RevokedAtUtc { get; set; }
        public DateTime? LastUsedAtUtc { get; set; }
    }
}
