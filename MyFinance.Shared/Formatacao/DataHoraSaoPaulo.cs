namespace MyFinance.Shared.Formatacao;

/// <summary>
/// Conversão de exibição das datas da área Admin.
///
/// As datas são gravadas e devolvidas pela API em UTC
/// (<see cref="DateTimeKind.Utc"/> ou sem Kind, vindas do JSON).
/// Aqui elas são tratadas explicitamente como UTC e convertidas
/// para America/Sao_Paulo só na hora de mostrar — o que está no
/// banco e o contrato da API não mudam.
///
/// O fuso é fixo (e não o do navegador) porque a área Admin é
/// operada pelo dono do sistema, em São Paulo: a exibição fica
/// igual para qualquer máquina que abra a tela e o comportamento
/// é determinístico e testável.
/// </summary>
public static class DataHoraSaoPaulo
{
    private static readonly TimeZoneInfo FusoSaoPaulo = ObterFusoSaoPaulo();

    private static TimeZoneInfo ObterFusoSaoPaulo()
    {
        try
        {
            // Linux/containers e o runtime do Blazor usam o nome IANA.
            return TimeZoneInfo.FindSystemTimeZoneById("America/Sao_Paulo");
        }
        catch (Exception ex) when (ex is TimeZoneNotFoundException or InvalidTimeZoneException)
        {
            // Fallback para ambientes que só conhecem o nome Windows.
            return TimeZoneInfo.FindSystemTimeZoneById("SA Eastern Standard Time");
        }
    }

    /// <summary>
    /// Converte um instante gravado em UTC para o horário de
    /// São Paulo. O valor de entrada é sempre tratado como UTC,
    /// qualquer que seja o <see cref="DateTime.Kind"/> (o JSON pode
    /// entregar Unspecified mesmo com o instante sendo UTC).
    /// </summary>
    public static DateTime ConverterDeUtc(DateTime dataUtc)
    {
        var utc = DateTime.SpecifyKind(dataUtc, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, FusoSaoPaulo);
    }

    /// <summary>Data e hora no fuso de São Paulo: "dd/MM/yyyy HH:mm".</summary>
    public static string FormatarDataHora(DateTime dataUtc)
        => ConverterDeUtc(dataUtc).ToString("dd/MM/yyyy HH:mm");

    /// <summary>Só a data no fuso de São Paulo: "dd/MM/yyyy".</summary>
    public static string FormatarData(DateTime dataUtc)
        => ConverterDeUtc(dataUtc).ToString("dd/MM/yyyy");
}
