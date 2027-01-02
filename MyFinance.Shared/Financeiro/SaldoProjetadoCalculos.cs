namespace MyFinance.Shared.Financeiro;

/// <summary>
/// Item mínimo de lançamento para o cálculo do saldo projetado:
/// a mesma regra do extrato — receita é Valor &gt;= 0, despesa é
/// Valor &lt; 0, e "realizado" é o flag Pago.
/// </summary>
public sealed class LancamentoSaldoItem
{
    public DateTime Data { get; set; }
    public decimal Valor { get; set; }
    public bool Pago { get; set; }
}

/// <summary>Quebra do saldo projetado, para exibição e explicação na tela.</summary>
public sealed class SaldoProjetadoResultado
{
    /// <summary>Saldo real até hoje: só lançamentos já pagos/recebidos com data até hoje.</summary>
    public decimal SaldoAtual { get; set; }

    /// <summary>Receitas pendentes de hoje até a data filtrada (inclusive). Valor positivo.</summary>
    public decimal EntradasPendentes { get; set; }

    /// <summary>Despesas pendentes de hoje até a data filtrada (inclusive). Valor positivo (módulo).</summary>
    public decimal DespesasPendentes { get; set; }

    /// <summary>SaldoAtual + EntradasPendentes - DespesasPendentes.</summary>
    public decimal SaldoProjetado { get; set; }
}

/// <summary>
/// Saldo que o usuário VAI TER na data filtrada no calendário do extrato:
///
///   Saldo projetado = saldo atual (realizado até hoje)
///                   + entradas pendentes de hoje até a data filtrada (inclusive)
///                   - despesas pendentes de hoje até a data filtrada (inclusive)
///
/// A base ("saldo atual") parte do SaldoReal que a API do extrato devolve.
/// Esse SaldoReal soma TODOS os pagos com data até o fim do mês exibido —
/// então um lançamento já marcado como pago com data futura dentro do
/// mesmo mês já está dentro dele. Para não contar esse valor em dobro
/// (nem antes da hora), os itens pagos do mês com data depois de hoje
/// são subtraídos da base: a base passa a ser "pagos até hoje", e item
/// pago nunca entra também como pendente.
///
/// Pendentes com data ANTES de hoje (vencidos e ainda não pagos) NÃO
/// entram na projeção: a fórmula combinada é "de hoje até o dia
/// filtrado". Eles continuam aparecendo nos cards de pendentes do mês.
///
/// As comparações são por dia (.Date), sem hora: um item do próprio
/// dia filtrado entra, um do dia seguinte não. "Hoje" é o dia local de
/// quem chama (a tela passa DateTime.Today, o mesmo critério que o
/// restante da página já usa para o mês vigente).
///
/// Pré-condição: os itens são os do mês exibido no extrato e o
/// saldoReal é o desse mesmo extrato/mês. A projeção só é exata
/// quando o mês exibido é o mês atual (é o caso que a tela mostra);
/// para outro mês faltariam os pendentes dos meses intermediários.
/// </summary>
public static class SaldoProjetadoCalculos
{
    public static SaldoProjetadoResultado Calcular(
        decimal saldoReal,
        IEnumerable<LancamentoSaldoItem> itensDoMes,
        DateTime hoje,
        DateTime dataFiltrada)
    {
        var diaHoje = hoje.Date;
        var diaAlvo = dataFiltrada.Date;

        var itens = itensDoMes.ToList();

        // Base até hoje: tira do SaldoReal os pagos do mês datados depois
        // de hoje (a API os inclui porque o SaldoReal vai até o fim do mês).
        var pagosDepoisDeHoje = itens
            .Where(i => i.Pago && i.Data.Date > diaHoje)
            .Sum(i => i.Valor);

        var saldoAtual = saldoReal - pagosDepoisDeHoje;

        var pendentesNoPeriodo = itens
            .Where(i => !i.Pago && i.Data.Date >= diaHoje && i.Data.Date <= diaAlvo)
            .ToList();

        var entradasPendentes = pendentesNoPeriodo
            .Where(i => i.Valor >= 0)
            .Sum(i => i.Valor);

        var despesasPendentes = pendentesNoPeriodo
            .Where(i => i.Valor < 0)
            .Sum(i => Math.Abs(i.Valor));

        return new SaldoProjetadoResultado
        {
            SaldoAtual = saldoAtual,
            EntradasPendentes = entradasPendentes,
            DespesasPendentes = despesasPendentes,
            SaldoProjetado = saldoAtual + entradasPendentes - despesasPendentes
        };
    }
}
