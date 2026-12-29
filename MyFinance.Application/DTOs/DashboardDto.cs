namespace MyFinance.Application.DTOs
{
    public class DashboardDto
    {
        public decimal TotalReceitas { get; set; }
        public decimal TotalDespesas { get; set; }
        public decimal SaldoTotal { get; set; }

        // Para o Gráfico de Rosca (Top categorias de despesa do mês de referência)
        public List<DashboardCategoriaDto> DespesasPorCategoria { get; set; } = new();

        // Para o gráfico/tabela de Previsibilidade de Caixa (6 meses a partir do mês de referência)
        public List<DashboardPrevisaoDto> PrevisaoProximosMeses { get; set; } = new();

        // Lucro do ano do mês de referência (não necessariamente o ano atual)
        public decimal LucroPrevistoAno { get; set; }

        // Mês/ano de referência efetivamente usados (após aplicar o padrão)
        public int MesReferencia { get; set; }
        public int AnoReferencia { get; set; }

        // Assinatura do pedido (conta, mês, ano e filtros normalizados).
        // O frontend só reutiliza o cache local quando a assinatura é igual.
        public string Assinatura { get; set; } = string.Empty;

        // Filtros normalizados que foram aplicados
        public string TipoAplicado { get; set; } = "Todos";
        public string SituacaoAplicada { get; set; } = "Todos";
        public Guid? CategoriaIdAplicada { get; set; }
        public bool TemFiltroAtivo { get; set; }

        // Insights reais do escopo filtrado
        public decimal ResultadoMesAnterior { get; set; }
        public decimal? VariacaoResultadoPercentual { get; set; }
        public decimal TotalPendenteMes { get; set; }
        public string? MaiorCategoriaDespesa { get; set; }
        public decimal MaiorCategoriaDespesaValor { get; set; }

        // Categorias presentes nos lançamentos do escopo (conta do usuário),
        // incluindo a categoria de sistema "Outros", para montar o filtro.
        public List<DashboardCategoriaFiltroDto> CategoriasDisponiveis { get; set; } = new();
    }

    public class DashboardCategoriaDto
    {
        public Guid CategoriaId { get; set; }
        public string Categoria { get; set; } = string.Empty;
        public decimal Valor { get; set; }
    }

    public class DashboardCategoriaFiltroDto
    {
        public Guid Id { get; set; }
        public string Nome { get; set; } = string.Empty;
        public string Tipo { get; set; } = string.Empty;
    }

    // DTO para alimentar o gráfico de colunas no Blazor
    public class DashboardPrevisaoDto
    {
        public string Mes { get; set; } = string.Empty;
        public int MesNumero { get; set; }
        public int Ano { get; set; }
        public DateTime Data { get; set; }
        public decimal Receitas { get; set; }
        public decimal Despesas { get; set; }
        public decimal SaldoPrevisto { get; set; }
    }
}
