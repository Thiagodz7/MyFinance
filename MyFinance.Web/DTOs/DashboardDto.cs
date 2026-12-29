namespace MyFinance.Web.DTOs
{
    public class DashboardDto
    {
        public string Id { get; set; } = "dashboard_atual";
        public decimal TotalReceitas { get; set; }
        public decimal TotalDespesas { get; set; }
        public decimal SaldoTotal { get; set; }

        public List<DashboardCategoriaDto> DespesasPorCategoria { get; set; } = new();

        // Para o Gráfico de Barras (Previsibilidade)
        public List<DashboardPrevisaoDto> PrevisaoProximosMeses { get; set; } = new();
        public decimal LucroPrevistoAno { get; set; }

        public int MesReferencia { get; set; }
        public int AnoReferencia { get; set; }

        // Assinatura do pedido (conta, mês, ano e filtros): o cache local só é
        // reutilizado quando a assinatura bate com o pedido atual.
        public string Assinatura { get; set; } = string.Empty;

        public string TipoAplicado { get; set; } = "Todos";
        public string SituacaoAplicada { get; set; } = "Todos";
        public Guid? CategoriaIdAplicada { get; set; }
        public bool TemFiltroAtivo { get; set; }

        public decimal ResultadoMesAnterior { get; set; }
        public decimal? VariacaoResultadoPercentual { get; set; }
        public decimal TotalPendenteMes { get; set; }
        public string? MaiorCategoriaDespesa { get; set; }
        public decimal MaiorCategoriaDespesaValor { get; set; }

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
