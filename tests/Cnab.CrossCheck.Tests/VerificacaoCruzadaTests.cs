namespace Cnab.CrossCheck.Tests;

/// <summary>
/// Plano de melhorias 2026-12, item 5(b): gera o mesmo título sintético com
/// esta biblioteca e com a BoletoNetCore 3.0.1.562 e compara os campos que as
/// duas implementam (inscrições, nosso número e DV, carteira, vencimento,
/// valor, espécie, juros, CEP, multa e contagens dos trailers). Diferenças
/// aceitas estão em <see cref="Comparador.Excecoes"/>, cada uma com o motivo.
/// </summary>
public class VerificacaoCruzadaTests
{
    public static TheoryData<string> Casos240 =>
    [
        nameof(CasosBancos.BancoDoBrasil240),
        nameof(CasosBancos.Santander240),
        nameof(CasosBancos.Caixa240),
        nameof(CasosBancos.Bradesco240),
        nameof(CasosBancos.Itau240),
        nameof(CasosBancos.Sicredi240),
        nameof(CasosBancos.Sicoob240),
    ];

    public static TheoryData<string> Casos400 =>
    [
        nameof(CasosBancos.BancoDoBrasil400),
        nameof(CasosBancos.Bradesco400),
        nameof(CasosBancos.Itau400),
        nameof(CasosBancos.Sicredi400),
    ];

    [Theory]
    [MemberData(nameof(Casos240))]
    public void Remessa240_CamposComunsIguaisABoletoNetCore(string nome) => Comparar(nome);

    [Theory]
    [MemberData(nameof(Casos400))]
    public void Remessa400_CamposComunsIguaisABoletoNetCore(string nome) => Comparar(nome);

    [Fact]
    public void Sicoob_NossoNumeroEDvIguais()
    {
        // Os formatos de 38-57 diferem (ver Comparador.Excecoes), mas o
        // número com DV deve ser o mesmo: 0000021 + DV 8 (cooperativa 0001,
        // cliente 0000019; o mesmo vetor do manual usado em Cnab.Tests).
        var caso = CasosBancos.Sicoob240;
        var nosso = Comparador.Registro(Geracao.GerarCnab(caso), "P", true)!;
        var deles = Comparador.Registro(Geracao.GerarBoletoNetCore(caso), "P", true)!;
        Assert.Equal(long.Parse(deles.Substring(37, 10)), long.Parse(nosso.Substring(37, 20).Trim()));
        Assert.Equal(218, long.Parse(deles.Substring(37, 10)));
    }

    [Fact]
    public void Sicredi_NossoNumeroEDvIguais()
    {
        var caso = CasosBancos.Sicredi240;
        var nosso = Comparador.Registro(Geracao.GerarCnab(caso), "P", true)!;
        var deles = Comparador.Registro(Geracao.GerarBoletoNetCore(caso), "P", true)!;
        Assert.Equal(deles.Substring(37, 9), nosso.Substring(37, 9));
        Assert.Equal("262000024", nosso.Substring(37, 9));
    }

    // As duas provas abaixo reintroduzem, na saída desta biblioteca, os
    // defeitos dos itens 1 e 3 do plano e confirmam que o comparador os acusa.

    [Fact]
    public void Comparador_AcusaCpfSemZerosAEsquerda_Item1()
    {
        var caso = CasosBancos.Itau400;
        var nosso = Geracao.GerarCnab(caso).ToArray();
        var i = Array.FindIndex(nosso, l => l[0] == '1');
        nosso[i] = nosso[i][..220] + "11144477735   " + nosso[i][234..];

        var divergencias = Comparador.Divergencias(caso, nosso, Geracao.GerarBoletoNetCore(caso));
        Assert.Contains(divergencias, d => d.StartsWith("pagador: tipo e número de inscrição", StringComparison.Ordinal));
    }

    [Fact]
    public void Comparador_AcusaConvenioBbECarteiraPeloUltimoDigito_Item3()
    {
        var bb = CasosBancos.BancoDoBrasil240;
        var nossoBb = Geracao.GerarCnab(bb).ToArray();
        nossoBb[0] = nossoBb[0][..32] + "1234567".PadRight(20) + nossoBb[0][52..];
        Assert.Contains(
            Comparador.Divergencias(bb, nossoBb, Geracao.GerarBoletoNetCore(bb)),
            d => d.StartsWith("BB: convênio", StringComparison.Ordinal));

        // Carteira "09" do Bradesco: o defeito gravava o último dígito (9);
        // C006 diz 1 = cobrança simples.
        var bradesco = CasosBancos.Bradesco240;
        var nosso = Geracao.GerarCnab(bradesco).ToArray();
        var p = Array.FindIndex(nosso, l => l[7] == '3' && l[13] == 'P');
        nosso[p] = nosso[p][..57] + "9" + nosso[p][58..];
        Assert.Contains(
            Comparador.Divergencias(bradesco, nosso, Geracao.GerarBoletoNetCore(bradesco)),
            d => d.StartsWith("código da carteira", StringComparison.Ordinal));
    }

    [Fact]
    public void Excecoes_SoCitamCamposComparados()
    {
        // Uma exceção que não corresponde a nenhum campo nunca seria usada e
        // daria a falsa impressão de cobrir uma diferença.
        var nomes = Comparador.Campos240.Select(c => c.Nome)
            .Concat([Comparador.ConvenioBb.Nome])
            .Concat(new[] { 1, 237, 341, 748 }.SelectMany(b => Comparador.Campos400(b)).Select(c => c.Nome))
            .ToHashSet(StringComparer.Ordinal);
        Assert.All(Comparador.Excecoes, e => Assert.Contains(e.Campo, nomes));
    }

    private static void Comparar(string nome)
    {
        var caso = CasosBancos.Obter(nome);
        var divergencias = Comparador.Divergencias(caso, Geracao.GerarCnab(caso), Geracao.GerarBoletoNetCore(caso));
        Assert.True(divergencias.Count == 0, $"{caso}:\n" + string.Join("\n", divergencias));
    }
}
