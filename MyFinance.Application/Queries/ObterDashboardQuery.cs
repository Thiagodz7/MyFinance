using MediatR;
using MyFinance.Application.DTOs;

namespace MyFinance.Application.Queries
{
    public class ObterDashboardQuery : IRequest<DashboardDto>
    {
        public Guid ContaId { get; set; }

        // Filtros opcionais do Dashboard. Sem parâmetros, o comportamento é o
        // histórico: mês/ano atuais e nenhum filtro.
        public int? Mes { get; set; }
        public int? Ano { get; set; }
        public string? Tipo { get; set; }
        public string? Situacao { get; set; }
        public Guid? CategoriaId { get; set; }

        public ObterDashboardQuery(Guid contaId)
        {
            ContaId = contaId;
        }

        public ObterDashboardQuery(Guid contaId, int? mes, int? ano, string? tipo, string? situacao, Guid? categoriaId)
            : this(contaId)
        {
            Mes = mes;
            Ano = ano;
            Tipo = tipo;
            Situacao = situacao;
            CategoriaId = categoriaId;
        }
    }
}
