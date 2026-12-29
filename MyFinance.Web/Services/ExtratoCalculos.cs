using System.Globalization;
using MyFinance.Web.DTOs;

namespace MyFinance.Web.Services
{
    /// <summary>
    /// Totais do mês separados entre o que já foi pago/recebido (realizado)
    /// e o que ainda está pendente. Despesas são devolvidas como valores
    /// positivos (módulo) para exibição; o sinal original fica no lançamento.
    /// </summary>
    public class ResumoRealizadoPendente
    {
        public decimal ReceitasRealizadas { get; set; }
        public decimal DespesasRealizadas { get; set; }
        public decimal ReceitasPendentes { get; set; }
        public decimal DespesasPendentes { get; set; }
    }

    /// <summary>Agregados de um dia do mês, usados pelo calendário do extrato.</summary>
    public class DiaResumo
    {
        public int Dia { get; set; }
        public decimal ReceitasRealizadas { get; set; }
        public decimal ReceitasPendentes { get; set; }
        public decimal DespesasRealizadas { get; set; }
        public decimal DespesasPendentes { get; set; }

        public bool TemMovimento =>
            ReceitasRealizadas != 0 || ReceitasPendentes != 0 ||
            DespesasRealizadas != 0 || DespesasPendentes != 0;

        /// <summary>Resultado líquido do dia (receitas menos despesas, realizadas e pendentes).</summary>
        public decimal SaldoLiquido =>
            ReceitasRealizadas + ReceitasPendentes - DespesasRealizadas - DespesasPendentes;
    }

    public enum OrdenacaoLancamento
    {
        Data,
        Descricao,
        Categoria,
        Valor,
        Situacao
    }

    /// <summary>
    /// Cálculos puros sobre os lançamentos do mês devolvidos pela API do extrato
    /// (que retorna todos os itens do mês, sem paginação). A regra é a mesma do
    /// backend: receita é Valor &gt;= 0, despesa é Valor &lt; 0, e "realizado"
    /// é o flag Pago. Os saldos da conta (anterior, real e previsto) continuam
    /// vindo prontos da API e não são recalculados aqui.
    /// </summary>
    public static class ExtratoCalculos
    {
        private static readonly CultureInfo CulturaPtBr = new("pt-BR");

        /// <summary>
        /// Formata um valor monetário de forma compacta para caber na casinha do
        /// calendário no celular: sem centavos e, a partir de mil, abreviado em
        /// pt-BR (ex.: 950 → "950", 1538 → "1,5k", 1500000 → "1,5 mi").
        /// O sinal é preservado; o chamador adiciona "+" quando fizer sentido.
        /// </summary>
        public static string FormatarCompacto(decimal valor)
        {
            var absoluto = Math.Abs(valor);

            if (absoluto < 999.5m)
                return valor.ToString("0", CulturaPtBr);

            if (absoluto < 999_500m)
            {
                var milhares = Math.Round(valor / 1000m, 1);
                return milhares.ToString("0.#", CulturaPtBr) + "k";
            }

            var milhoes = Math.Round(valor / 1_000_000m, 1);
            return milhoes.ToString("0.#", CulturaPtBr) + " mi";
        }

        public static ResumoRealizadoPendente CalcularResumo(IEnumerable<LancamentoDto> itens)
        {
            var resumo = new ResumoRealizadoPendente();

            foreach (var item in itens)
            {
                if (item.Valor >= 0)
                {
                    if (item.Pago) resumo.ReceitasRealizadas += item.Valor;
                    else resumo.ReceitasPendentes += item.Valor;
                }
                else
                {
                    if (item.Pago) resumo.DespesasRealizadas += Math.Abs(item.Valor);
                    else resumo.DespesasPendentes += Math.Abs(item.Valor);
                }
            }

            return resumo;
        }

        public static Dictionary<int, DiaResumo> AgregarPorDia(IEnumerable<LancamentoDto> itens)
        {
            var dias = new Dictionary<int, DiaResumo>();

            foreach (var item in itens)
            {
                var dia = item.Data.Day;
                if (!dias.TryGetValue(dia, out var resumoDia))
                {
                    resumoDia = new DiaResumo { Dia = dia };
                    dias[dia] = resumoDia;
                }

                if (item.Valor >= 0)
                {
                    if (item.Pago) resumoDia.ReceitasRealizadas += item.Valor;
                    else resumoDia.ReceitasPendentes += item.Valor;
                }
                else
                {
                    if (item.Pago) resumoDia.DespesasRealizadas += Math.Abs(item.Valor);
                    else resumoDia.DespesasPendentes += Math.Abs(item.Valor);
                }
            }

            return dias;
        }

        public static List<LancamentoDto> Filtrar(
            IEnumerable<LancamentoDto> itens,
            string? busca,
            string tipo,
            Guid? categoriaId,
            string situacao,
            string recorrencia,
            int? dia)
        {
            IEnumerable<LancamentoDto> resultado = itens;

            if (!string.IsNullOrWhiteSpace(busca))
            {
                var termo = busca.Trim();
                resultado = resultado.Where(l =>
                    (l.Descricao ?? string.Empty).Contains(termo, StringComparison.OrdinalIgnoreCase) ||
                    (l.Categoria ?? string.Empty).Contains(termo, StringComparison.OrdinalIgnoreCase));
            }

            if (tipo == "Receitas")
                resultado = resultado.Where(l => l.Valor >= 0);
            else if (tipo == "Despesas")
                resultado = resultado.Where(l => l.Valor < 0);

            if (categoriaId.HasValue && categoriaId.Value != Guid.Empty)
                resultado = resultado.Where(l => l.CategoriaId == categoriaId.Value);

            if (situacao == "Realizados")
                resultado = resultado.Where(l => l.Pago);
            else if (situacao == "Pendentes")
                resultado = resultado.Where(l => !l.Pago);

            if (recorrencia == "Recorrentes")
                resultado = resultado.Where(l => l.EhRecorrente);
            else if (recorrencia == "Avulsos")
                resultado = resultado.Where(l => !l.EhRecorrente);

            if (dia.HasValue)
                resultado = resultado.Where(l => l.Data.Day == dia.Value);

            return resultado.ToList();
        }

        public static List<LancamentoDto> Ordenar(
            IEnumerable<LancamentoDto> itens,
            OrdenacaoLancamento campo,
            bool ascendente)
        {
            IOrderedEnumerable<LancamentoDto> ordenado = campo switch
            {
                OrdenacaoLancamento.Descricao => ascendente
                    ? itens.OrderBy(l => l.Descricao, StringComparer.OrdinalIgnoreCase)
                    : itens.OrderByDescending(l => l.Descricao, StringComparer.OrdinalIgnoreCase),
                OrdenacaoLancamento.Categoria => ascendente
                    ? itens.OrderBy(l => l.Categoria, StringComparer.OrdinalIgnoreCase)
                    : itens.OrderByDescending(l => l.Categoria, StringComparer.OrdinalIgnoreCase),
                OrdenacaoLancamento.Valor => ascendente
                    ? itens.OrderBy(l => l.Valor)
                    : itens.OrderByDescending(l => l.Valor),
                OrdenacaoLancamento.Situacao => ascendente
                    ? itens.OrderBy(l => l.Pago)
                    : itens.OrderByDescending(l => l.Pago),
                _ => ascendente
                    ? itens.OrderBy(l => l.Data)
                    : itens.OrderByDescending(l => l.Data),
            };

            // Desempate estável pela data (e descrição) quando o campo principal não é a data.
            if (campo != OrdenacaoLancamento.Data)
            {
                ordenado = ordenado
                    .ThenBy(l => l.Data)
                    .ThenBy(l => l.Descricao, StringComparer.OrdinalIgnoreCase);
            }

            return ordenado.ToList();
        }
    }
}
