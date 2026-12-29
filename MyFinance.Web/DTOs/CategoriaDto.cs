namespace MyFinance.Web.DTOs
{
    public class CategoriaDto
    {
        public Guid Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty; // "Receita" ou "Despesa"
        public bool Ativo { get; set; }
        public bool EhSistema { get; set; }
    }
}