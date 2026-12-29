using MediatR;
using MyFinance.Application.DTOs;
using MyFinance.Application.Queries;
using MyFinance.Domain.Entities;
using MyFinance.Domain.Interfaces;
using MyFinance.Shared.Enums;
using System.Globalization;

namespace MyFinance.Application.Handlers
{
    public class ObterDashboardHandler : IRequestHandler<ObterDashboardQuery, DashboardDto>
    {
        private readonly ILancamentoRepository _lancamentoRepo;
        private readonly IContaRepository _contaRepo;

        public ObterDashboardHandler(ILancamentoRepository lancamentoRepo, IContaRepository contaRepo)
        {
            _lancamentoRepo = lancamentoRepo;
            _contaRepo = contaRepo;
        }

        // Normaliza o filtro de tipo para os valores canônicos usados na
        // assinatura e na tela. Qualquer valor desconhecido vira "Todos",
        // mantendo compatibilidade com chamadas antigas.
        public static string NormalizarTipo(string? tipo)
        {
            if (string.IsNullOrWhiteSpace(tipo)) return "Todos";
            var t = tipo.Trim().ToLowerInvariant();
            if (t.StartsWith("receita")) return "Receitas";
            if (t.StartsWith("despesa")) return "Despesas";
            return "Todos";
        }

        public static string NormalizarSituacao(string? situacao)
        {
            if (string.IsNullOrWhiteSpace(situacao)) return "Todos";
            var s = situacao.Trim().ToLowerInvariant();
            if (s.StartsWith("realiz") || s.StartsWith("pago")) return "Realizados";
            if (s.StartsWith("pend")) return "Pendentes";
            return "Todos";
        }

        public async Task<DashboardDto> Handle(ObterDashboardQuery request, CancellationToken cancellationToken)
        {
            List<Lancamento> todosLancamentos;

            if (request.ContaId == Guid.Empty)
            {
                var contas = await _contaRepo.GetAllAsync();

                var idsContasReais = contas
                    .Where(c => c.Tipo != TipoConta.Simulacao)
                    .Select(c => c.Id)
                    .ToList();

                var lancamentosBrutos = await _lancamentoRepo.GetAllAsync();

                todosLancamentos = lancamentosBrutos
                    .Where(l => idsContasReais.Contains(l.ContaId))
                    .ToList();
            }
            else
            {
                todosLancamentos = (await _lancamentoRepo.GetByContaIdAsync(request.ContaId)).ToList();
            }

            // Mês/ano de referência: parâmetros válidos ou, na ausência, o mês atual
            // (comportamento histórico da chamada sem parâmetros).
            var agora = DateTime.Now;
            var mesRef = request.Mes is >= 1 and <= 12 ? request.Mes.Value : agora.Month;
            var anoRef = request.Ano is >= 1 and <= 9999 ? request.Ano.Value : agora.Year;
            var referencia = new DateTime(anoRef, mesRef, 1);

            var tipo = NormalizarTipo(request.Tipo);
            var situacao = NormalizarSituacao(request.Situacao);
            var categoriaId = request.CategoriaId is { } c && c != Guid.Empty ? c : (Guid?)null;

            bool PassaNoFiltro(Lancamento l)
            {
                if (tipo == "Receitas" && l.Valor <= 0) return false;
                if (tipo == "Despesas" && l.Valor >= 0) return false;
                if (situacao == "Realizados" && !l.Pago) return false;
                if (situacao == "Pendentes" && l.Pago) return false;
                if (categoriaId.HasValue && l.CategoriaId != categoriaId.Value) return false;
                return true;
            }

            // Uma única semântica: cards, gráfico, insights e grade de 6 meses
            // enxergam exatamente este conjunto filtrado.
            var filtrados = todosLancamentos.Where(PassaNoFiltro).ToList();

            var lancamentosMes = filtrados
                .Where(l => l.DataVencimento.Month == mesRef && l.DataVencimento.Year == anoRef)
                .ToList();

            var receitas = lancamentosMes.Where(l => l.Valor > 0).Sum(l => l.Valor);
            var despesas = lancamentosMes.Where(l => l.Valor < 0).Sum(l => l.Valor);
            var resultadoMes = receitas + despesas;

            var porCategoria = lancamentosMes
                .Where(l => l.Valor < 0)
                .GroupBy(l => new { l.CategoriaId, Nome = l.Categoria?.Nome ?? "Sem Categoria" })
                .Select(g => new DashboardCategoriaDto
                {
                    CategoriaId = g.Key.CategoriaId,
                    Categoria = g.Key.Nome,
                    Valor = Math.Abs(g.Sum(l => l.Valor))
                })
                        .OrderByDescending(x => x.Valor)
                        .ToList();

            var lucroAno = filtrados
                .Where(l => l.DataVencimento.Year == anoRef)
                .Sum(l => l.Valor);

            // Grade/gráfico de 6 meses começando no mês de referência, com o
            // saldo acumulado dos lançamentos filtrados até o fim de cada mês.
            var previsoes = new List<DashboardPrevisaoDto>();
            var fimMesRef = new DateTime(anoRef, mesRef, DateTime.DaysInMonth(anoRef, mesRef), 23, 59, 59);
            decimal saldoAcumulado = filtrados.Where(l => l.DataVencimento <= fimMesRef).Sum(l => l.Valor);

            for (int i = 0; i <= 5; i++)
            {
                var dataAlvo = referencia.AddMonths(i);

                decimal receitasMes;
                decimal despesasMes;

                if (i == 0)
                {
                    receitasMes = receitas;
                    despesasMes = despesas;
                }
                else
                {
                    var lancamentosMesAlvo = filtrados
                        .Where(l => l.DataVencimento.Month == dataAlvo.Month && l.DataVencimento.Year == dataAlvo.Year)
                        .ToList();

                    receitasMes = lancamentosMesAlvo.Where(l => l.Valor > 0).Sum(l => l.Valor);
                    despesasMes = lancamentosMesAlvo.Where(l => l.Valor < 0).Sum(l => l.Valor);

                    saldoAcumulado += (receitasMes + despesasMes);
                }

                previsoes.Add(new DashboardPrevisaoDto
                {
                    Mes = CultureInfo.CurrentCulture.DateTimeFormat.GetAbbreviatedMonthName(dataAlvo.Month).ToUpper(),
                    MesNumero = dataAlvo.Month,
                    Ano = dataAlvo.Year,
                    Data = dataAlvo,
                    Receitas = receitasMes,
                    Despesas = Math.Abs(despesasMes),
                    SaldoPrevisto = saldoAcumulado
                });
            }

            // Insights reais do escopo filtrado
            var referenciaAnterior = referencia.AddMonths(-1);
            var resultadoMesAnterior = filtrados
                .Where(l => l.DataVencimento.Month == referenciaAnterior.Month && l.DataVencimento.Year == referenciaAnterior.Year)
                .Sum(l => l.Valor);

            decimal? variacaoPercentual = resultadoMesAnterior != 0
                ? (resultadoMes - resultadoMesAnterior) / Math.Abs(resultadoMesAnterior) * 100m
                : null;

            var totalPendenteMes = lancamentosMes.Where(l => !l.Pago).Sum(l => l.Valor);

            var maiorCategoria = porCategoria.FirstOrDefault();

            // Categorias disponíveis para o filtro: derivadas dos lançamentos do
            // próprio escopo (conta + filtro global por usuário dos repositórios),
            // o que inclui a categoria de sistema "Outros" quando ela é usada.
            var categoriasDisponiveis = todosLancamentos
                .Where(l => l.Categoria != null)
                .GroupBy(l => l.CategoriaId)
                .Select(g => new DashboardCategoriaFiltroDto
                {
                    Id = g.Key,
                    Nome = g.First().Categoria!.Nome,
                    Tipo = g.First().Categoria!.Tipo.ToString()
                })
                .OrderBy(c => c.Tipo)
                .ThenBy(c => c.Nome)
                .ToList();

            var assinatura = string.Join("|",
                request.ContaId.ToString("N"),
                anoRef,
                mesRef,
                tipo,
                situacao,
                categoriaId?.ToString("N") ?? string.Empty);

            return new DashboardDto
            {
                TotalReceitas = receitas,
                TotalDespesas = Math.Abs(despesas),
                SaldoTotal = resultadoMes,
                LucroPrevistoAno = lucroAno,
                DespesasPorCategoria = porCategoria,
                PrevisaoProximosMeses = previsoes,
                MesReferencia = mesRef,
                AnoReferencia = anoRef,
                Assinatura = assinatura,
                TipoAplicado = tipo,
                SituacaoAplicada = situacao,
                CategoriaIdAplicada = categoriaId,
                TemFiltroAtivo = tipo != "Todos" || situacao != "Todos" || categoriaId.HasValue,
                ResultadoMesAnterior = resultadoMesAnterior,
                VariacaoResultadoPercentual = variacaoPercentual,
                TotalPendenteMes = totalPendenteMes,
                MaiorCategoriaDespesa = maiorCategoria?.Categoria,
                MaiorCategoriaDespesaValor = maiorCategoria?.Valor ?? 0m,
                CategoriasDisponiveis = categoriasDisponiveis
            };
        }
    }
}
