using MyFinance.Shared.Formatacao;
using Xunit;

namespace MyFinance.Tests;

/// <summary>
/// Conversão de exibição das datas da área Admin: o instante é
/// gravado/devolvido em UTC e tem que aparecer em America/Sao_Paulo
/// (UTC-3). Caso real de produção (30/12/2026): um acesso às 21:27
/// de Brasília aparecia como 31/12/2026 00:27 (UTC puro).
/// Os testes são determinísticos: não dependem do fuso da máquina
/// que roda a suíte, porque o helper usa o fuso fixo de São Paulo.
/// </summary>
public class DataHoraSaoPauloTests
{
    [Fact]
    public void Converte_o_instante_de_producao_de_utc_para_sao_paulo()
    {
        var utc = new DateTime(2026, 12, 31, 0, 27, 0, DateTimeKind.Utc);

        var convertido = DataHoraSaoPaulo.ConverterDeUtc(utc);

        Assert.Equal(new DateTime(2026, 12, 30, 21, 27, 0), convertido);
        Assert.Equal("30/12/2026 21:27", DataHoraSaoPaulo.FormatarDataHora(utc));
    }

    [Fact]
    public void Kind_unspecified_e_tratado_como_utc()
    {
        // O JSON pode entregar a data sem Kind mesmo o instante
        // sendo UTC: a conversão não pode depender disso.
        var semKind = new DateTime(2026, 12, 31, 0, 27, 0, DateTimeKind.Unspecified);

        Assert.Equal("30/12/2026 21:27", DataHoraSaoPaulo.FormatarDataHora(semKind));
    }

    [Fact]
    public void Formatar_data_usa_o_dia_de_sao_paulo()
    {
        // 01:00 UTC ainda é 22:00 do dia anterior em São Paulo.
        var madrugadaUtc = new DateTime(2026, 12, 31, 1, 0, 0, DateTimeKind.Utc);
        Assert.Equal("30/12/2026", DataHoraSaoPaulo.FormatarData(madrugadaUtc));

        // Meio do dia UTC cai no mesmo dia em São Paulo.
        var meioDiaUtc = new DateTime(2026, 12, 30, 15, 0, 0, DateTimeKind.Utc);
        Assert.Equal("30/12/2026", DataHoraSaoPaulo.FormatarData(meioDiaUtc));
    }
}
