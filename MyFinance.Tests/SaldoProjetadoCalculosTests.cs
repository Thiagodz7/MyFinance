using MyFinance.Shared.Financeiro;
using Xunit;

namespace MyFinance.Tests;

/// <summary>
/// Saldo projetado até o dia filtrado no calendário do extrato:
/// saldo atual (pagos até hoje) + pendentes que entram - pendentes
/// que saem, de hoje até o dia filtrado, incluindo o dia filtrado.
/// Datas fixas: os testes não dependem do relógio da máquina.
/// "Hoje" dos cenários é 01/01/2027 e o dia filtrado é 10/01/2027.
/// </summary>
public class SaldoProjetadoCalculosTests
{
    private static readonly DateTime Hoje = new(2027, 1, 1);
    private static readonly DateTime DiaFiltrado = new(2027, 1, 10);

    private static LancamentoSaldoItem Item(int dia, decimal valor, bool pago)
        => new() { Data = new DateTime(2027, 1, dia), Valor = valor, Pago = pago };

    [Fact]
    public void Sem_pendentes_o_projetado_e_o_saldo_atual()
    {
        // SaldoReal de 1.000,00 vindo só de pagos até hoje.
        var itens = new[] { Item(1, 1000m, pago: true) };

        var resultado = SaldoProjetadoCalculos.Calcular(1000m, itens, Hoje, DiaFiltrado);

        Assert.Equal(1000m, resultado.SaldoAtual);
        Assert.Equal(0m, resultado.EntradasPendentes);
        Assert.Equal(0m, resultado.DespesasPendentes);
        Assert.Equal(1000m, resultado.SaldoProjetado);
    }

    [Fact]
    public void So_entradas_pendentes_somam_no_projetado()
    {
        var itens = new[]
        {
            Item(1, 1000m, pago: true),
            Item(5, 500m, pago: false)
        };

        var resultado = SaldoProjetadoCalculos.Calcular(1000m, itens, Hoje, DiaFiltrado);

        Assert.Equal(500m, resultado.EntradasPendentes);
        Assert.Equal(1500m, resultado.SaldoProjetado);
    }

    [Fact]
    public void So_despesas_pendentes_subtraem_do_projetado()
    {
        var itens = new[]
        {
            Item(1, 1000m, pago: true),
            Item(5, -300m, pago: false)
        };

        var resultado = SaldoProjetadoCalculos.Calcular(1000m, itens, Hoje, DiaFiltrado);

        Assert.Equal(300m, resultado.DespesasPendentes);
        Assert.Equal(700m, resultado.SaldoProjetado);
    }

    [Fact]
    public void Pendente_no_proprio_dia_filtrado_entra_na_conta()
    {
        var itens = new[]
        {
            Item(1, 1000m, pago: true),
            Item(10, 200m, pago: false),
            Item(10, -50m, pago: false)
        };

        var resultado = SaldoProjetadoCalculos.Calcular(1000m, itens, Hoje, DiaFiltrado);

        Assert.Equal(1150m, resultado.SaldoProjetado);
    }

    [Fact]
    public void Pendente_depois_do_dia_filtrado_fica_de_fora()
    {
        var itens = new[]
        {
            Item(1, 1000m, pago: true),
            Item(11, 900m, pago: false),
            Item(20, -900m, pago: false)
        };

        var resultado = SaldoProjetadoCalculos.Calcular(1000m, itens, Hoje, DiaFiltrado);

        Assert.Equal(1000m, resultado.SaldoProjetado);
    }

    [Fact]
    public void Pendente_de_hoje_entra_e_pendente_vencido_antes_de_hoje_nao()
    {
        // Fórmula combinada: de hoje (inclusive) até o dia filtrado.
        var itens = new[]
        {
            Item(1, 1000m, pago: true),
            Item(1, 100m, pago: false)
        };

        var resultado = SaldoProjetadoCalculos.Calcular(1000m, itens, Hoje, DiaFiltrado);

        Assert.Equal(1100m, resultado.SaldoProjetado);
    }

    [Fact]
    public void Pendente_com_data_antes_de_hoje_nao_entra_na_projeca()
    {
        var ontem = new LancamentoSaldoItem
        {
            Data = new DateTime(2026, 12, 31),
            Valor = -400m,
            Pago = false
        };
        var itens = new[] { Item(1, 1000m, pago: true), ontem };

        var resultado = SaldoProjetadoCalculos.Calcular(1000m, itens, Hoje, DiaFiltrado);

        Assert.Equal(0m, resultado.DespesasPendentes);
        Assert.Equal(1000m, resultado.SaldoProjetado);
    }

    [Fact]
    public void Pago_com_data_futura_no_mes_nao_conta_em_dobro_nem_antes_da_hora()
    {
        // A API monta o SaldoReal com todos os pagos até o fim do mês:
        // os 2.000,00 abaixo incluem um salário de 1.000,00 já marcado
        // como pago, mas datado de 20/01 (depois de hoje e depois do
        // dia filtrado). Ele não pode inflar a base "até hoje" nem
        // entrar de novo como pendente.
        var itens = new[]
        {
            Item(1, 1000m, pago: true),
            Item(20, 1000m, pago: true),
            Item(5, -100m, pago: false)
        };

        var resultado = SaldoProjetadoCalculos.Calcular(2000m, itens, Hoje, DiaFiltrado);

        Assert.Equal(1000m, resultado.SaldoAtual);
        Assert.Equal(900m, resultado.SaldoProjetado);
    }

    [Fact]
    public void Combinacao_de_entradas_e_despesas_pendentes()
    {
        var itens = new[]
        {
            Item(1, 2000m, pago: true),
            Item(3, 800m, pago: false),
            Item(7, -350m, pago: false),
            Item(10, -150m, pago: false)
        };

        var resultado = SaldoProjetadoCalculos.Calcular(2000m, itens, Hoje, DiaFiltrado);

        Assert.Equal(800m, resultado.EntradasPendentes);
        Assert.Equal(500m, resultado.DespesasPendentes);
        Assert.Equal(2300m, resultado.SaldoProjetado);
    }
}
