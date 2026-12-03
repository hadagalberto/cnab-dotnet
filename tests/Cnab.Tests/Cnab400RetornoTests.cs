namespace Cnab.Tests;

using Cnab.Arquivo;
using Cnab.Layouts.Cnab240;
using Cnab.Layouts.Cnab400;
using Cnab.Modelo;
using Xunit;

/// <summary>Leitura de retorno CNAB 400, tabelas de ocorrências, valores e round-trip.</summary>
public class Cnab400RetornoTests
{
    [Fact]
    public void RetornoItau_ParseiaOcorrenciaTarifasValoresDataCreditoEMotivo378()
    {
        var retorno = LeitorRetorno400.Ler(EscritorDeArquivo.Montar(ItauRetorno()));
        Assert.Equal(Bancos.Itau, retorno.Banco);
        Assert.Equal(new DateOnly(2026, 11, 20), retorno.HeaderArquivo.DataGeracao);
        Assert.Equal(new DateOnly(2026, 11, 21), retorno.HeaderArquivo.DataCredito);
        var item = Assert.Single(retorno.Itens);
        Assert.Equal("98712345", item.NossoNumero);
        Assert.Equal("NF000001", item.SeuNumero);
        Assert.Equal("06", item.Ocorrencia!.Codigo);
        Assert.Equal(FamiliaOcorrencia.Liquidacao, item.Ocorrencia.Familia);
        Assert.Equal("03", Assert.Single(item.Motivos).Codigo);
        Assert.Equal(1500.50m, item.Valores!.ValorTitulo);
        Assert.Equal(1500.50m, item.Valores.ValorPago);
        Assert.Equal(2.50m, item.Valores.Tarifa);
        Assert.Equal(0.10m, item.Valores.Iof);
        Assert.Equal(0.75m, item.Valores.Desconto);
        Assert.Equal(1.25m, item.Valores.JurosMulta);
        Assert.Equal(new DateOnly(2026, 11, 20), item.Valores.DataOcorrencia);
        Assert.Equal(new DateOnly(2026, 11, 21), item.Valores.DataCredito);
        Assert.Equal(ItauRetorno(), LeitorRetorno400.EscreverLinhas(retorno));
    }

    [Fact]
    public void RetornoBradesco_ParseiaMotivos319EDataCredito296()
    {
        var retorno = LeitorRetorno400.Ler(EscritorDeArquivo.Montar(BradescoRetorno()), Bancos.Bradesco);
        Assert.Equal(Bancos.Bradesco, retorno.Banco);
        Assert.Equal(new DateOnly(2026, 11, 20), retorno.HeaderArquivo.DataGeracao);
        var item = Assert.Single(retorno.Itens);
        Assert.Equal("03", item.Ocorrencia!.Codigo);
        Assert.Equal(FamiliaOcorrencia.EntradaRejeitada, item.Ocorrencia.Familia);
        Assert.Equal(["08", "09"], item.Motivos.Select(m => m.Codigo));
        Assert.Equal(2.50m, item.Valores!.Tarifa);
        Assert.Equal(1500.50m, item.Valores.ValorPago);
        Assert.Equal(new DateOnly(2026, 11, 21), item.Valores.DataCredito);
        Assert.Equal(BradescoRetorno(), LeitorRetorno400.EscreverLinhas(retorno));
    }

    [Fact]
    public void RetornoSicredi_ParseiaLiquidacaoPixMotivoEDataAnsi()
    {
        var retorno = LeitorRetorno400.Ler(EscritorDeArquivo.Montar(SicrediRetorno()), Bancos.Sicredi);
        Assert.Equal(Bancos.Sicredi, retorno.Banco);
        Assert.Equal(new DateOnly(2026, 11, 20), retorno.HeaderArquivo.DataGeracao);
        var item = Assert.Single(retorno.Itens);
        Assert.Equal("06", item.Ocorrencia!.Codigo);
        Assert.Equal("P1", Assert.Single(item.Motivos).Codigo);
        Assert.Equal(1500.50m, item.Valores!.ValorPago);
        Assert.Equal(new DateOnly(2026, 11, 21), item.Valores.DataCredito);
        Assert.Equal(SicrediRetorno(), LeitorRetorno400.EscreverLinhas(retorno));
    }

    [Fact]
    public void RetornoInter_ParseiaOcorrencia90ValorPago160EDataCredito173()
    {
        var retorno = LeitorRetorno400.Ler(EscritorDeArquivo.Montar(InterRetorno()), Bancos.Inter);
        Assert.Equal(Bancos.Inter, retorno.Banco);
        var item = Assert.Single(retorno.Itens);
        Assert.Equal("06", item.Ocorrencia!.Codigo);
        Assert.Equal("Pago", item.Ocorrencia.Descricao);
        Assert.Equal(1500.50m, item.Valores!.ValorTitulo);
        Assert.Equal(1500.50m, item.Valores.ValorPago);
        Assert.Equal(new DateOnly(2026, 11, 20), item.Valores.DataOcorrencia);
        Assert.Equal(new DateOnly(2026, 11, 21), item.Valores.DataCredito);
        Assert.Equal(InterRetorno(), LeitorRetorno400.EscreverLinhas(retorno));
    }

    [Fact]
    public void Retorno_RejeitaLinhaComTamanhoIncorreto()
    {
        var linhas = ItauRetorno().ToList();
        linhas[1] = linhas[1][..^1];
        var ex = Assert.Throws<TamanhoRegistroException>(
            () => LeitorRetorno400.Ler(EscritorDeArquivo.Montar(linhas), Bancos.Itau));
        Assert.Equal(400, ex.Esperado);
        Assert.Equal(399, ex.Encontrado);
        Assert.Equal(2, ex.Linha);
    }

    [Fact]
    public void Tabelas400_ContemOcorrenciasEMotivosPublicados()
    {
        Assert.Equal("Liquidação normal", TabelasOcorrencias400.Obter(Bancos.Bradesco, "06").Descricao);
        Assert.Equal("Entrada rejeitada", TabelasOcorrencias400.Obter(Bancos.Itau, "03").Descricao);
        Assert.Equal("Liquidação normal", TabelasOcorrencias400.Obter(Bancos.Sicredi, "06").Descricao);
        Assert.Equal("Custas de protesto", TabelasOcorrencias400.ObterMotivo(Bancos.Bradesco, "08"));
        Assert.Equal("Sem fundos — 2ª apresentação", TabelasOcorrencias400.ObterMotivo(Bancos.Itau, "12"));
        Assert.Equal("Confirmado com QrCode", TabelasOcorrencias400.ObterMotivo(Bancos.Sicredi, "P1"));
        Assert.Throws<ArgumentException>(() => TabelasOcorrencias400.Obter(Bancos.Itau, "99"));
        Assert.Throws<ArgumentException>(() => TabelasOcorrencias400.ObterMotivo(Bancos.Itau, "ZZ"));
    }

    private static IReadOnlyList<string> ItauRetorno() =>
    [
        Milestone3Fixtures.NovaLinha400()
            .Por(1, "0").Por(2, "2").Por(3, "RETORNO")
            .Por(10, "01").Por(12, "COBRANCA")
            .Por(47, "EMPRESA TESTE LTDA")
            .Por(77, "341").Por(80, "BANCO ITAU SA")
            .Por(95, "201126").Por(101, "01600").Por(106, "BPI")
            .Por(109, "00001").Por(114, "211126").Por(395, "000001").ToString(),
        Milestone3Fixtures.NovaLinha400()
            .Por(1, "1").Por(2, "02").Por(4, "00000000000191")
            .Por(18, "0057").Por(22, "00").Por(24, "12345").Por(29, "7")
            .Por(38, "NF000001")
            .Por(63, "98712345").Por(83, "109").Por(86, "98712345").Por(94, "1")
            .Por(108, "I").Por(109, "06").Por(111, "201126")
            .Por(117, "NF000001").Por(127, "98712345")
            .Por(147, "201226").Por(153, "0000000150050")
            .Por(166, "341").Por(174, "01")
            .Por(176, "0000000000250").Por(215, "0000000000010")
            .Por(228, "0000000000000").Por(241, "0000000000075")
            .Por(254, "0000000150050").Por(267, "0000000000125")
            .Por(296, "211126").Por(378, "03")
            .Por(395, "000002").ToString(),
        Milestone3Fixtures.NovaLinha400()
            .Por(1, "9").Por(2, "2").Por(3, "01").Por(5, "341")
            .Por(18, "00000001").Por(26, "00000000150050")
            .Por(395, "000003").ToString(),
    ];

    private static IReadOnlyList<string> BradescoRetorno() =>
    [
        Milestone3Fixtures.NovaLinha400()
            .Por(1, "0").Por(2, "2").Por(3, "RETORNO")
            .Por(10, "01").Por(12, "COBRANCA")
            .Por(27, "00623").Por(47, "EMPRESA TESTE LTDA")
            .Por(77, "237").Por(80, "Bradesco")
            .Por(95, "201126").Por(101, "01600000").Por(109, "00001")
            .Por(380, "211126").Por(395, "000001").ToString(),
        Milestone3Fixtures.NovaLinha400()
            .Por(1, "1").Por(2, "02").Por(4, "00000000000191")
            .Por(21, "00000000000623")
            .Por(38, "NF000001").Por(71, "19" + "0000098712345")
            .Por(108, "1").Por(109, "03").Por(111, "201126")
            .Por(117, "NF000001").Por(127, "00000000000000987123")
            .Por(147, "201226").Por(153, "0000000150050")
            .Por(174, "01").Por(176, "0000000000250")
            .Por(254, "0000000150050").Por(296, "211126")
            .Por(319, "0809").Por(395, "000002").ToString(),
        Milestone3Fixtures.NovaLinha400()
            .Por(1, "9").Por(2, "2").Por(3, "01").Por(5, "237")
            .Por(18, "00000001").Por(26, "00000000150050")
            .Por(395, "000003").ToString(),
    ];

    private static IReadOnlyList<string> SicrediRetorno() =>
    [
        Milestone3Fixtures.NovaLinha400()
            .Por(1, "0").Por(2, "2").Por(3, "RETORNO")
            .Por(10, "01").Por(12, "COBRANCA")
            .Por(27, "00623")
            .Por(77, "748").Por(80, "BANSICREDI")
            .Por(95, "20261120").Por(111, "0000001")
            .Por(390, "99.99").Por(395, "000001").ToString(),
        Milestone3Fixtures.NovaLinha400()
            .Por(1, "1").Por(2, "A").Por(14, "A")
            .Por(48, "98712345").Por(109, "06").Por(111, "201126")
            .Por(117, "NF000001").Por(147, "201226").Por(153, "0000000150050")
            .Por(175, "A").Por(176, "0000000000250")
            .Por(254, "0000000150050").Por(267, "0000000000125")
            .Por(319, "P1").Por(329, "20261121").Por(395, "000002").ToString(),
        Milestone3Fixtures.NovaLinha400()
            .Por(1, "9").Por(2, "2").Por(3, "748").Por(6, "00623")
            .Por(395, "000003").ToString(),
    ];

    private static IReadOnlyList<string> InterRetorno() =>
    [
        Milestone3Fixtures.NovaLinha400()
            .Por(1, "0").Por(2, "2").Por(3, "RETORNO")
            .Por(10, "01").Por(12, "COBRANCA")
            .Por(47, "EMPRESA TESTE LTDA")
            .Por(77, "077").Por(80, "INTER").Por(95, "201126")
            .Por(395, "000001").ToString(),
        Milestone3Fixtures.NovaLinha400()
            .Por(1, "1").Por(2, "02").Por(4, "00000000000191")
            .Por(21, "112").Por(24, "0001").Por(28, "0000012345")
            .Por(38, "NF000001")
            .Por(71, "00098712345").Por(87, "112")
            .Por(90, "06").Por(92, "201126").Por(98, "NF000001")
            .Por(108, "00098712345").Por(119, "201226").Por(125, "0000000150050")
            .Por(138, "077").Por(141, "0001").Por(145, "01")
            .Por(160, "0000000150050").Por(173, "211126")
            .Por(182, "PAGADOR TESTE LTDA")
            // Item 1 do plano 2026-12: CPF/CNPJ do pagador 227-240 é Num(14),
            // "caso CPF, completo com zeros à esquerda" (manual Inter CNAB 400
            // V2.2, seção 5.2, item 28).
            .Por(227, "00011144477735").Por(381, "0000001")
            .Por(395, "000002").ToString(),
        Milestone3Fixtures.NovaLinha400()
            .Por(1, "9").Por(2, "2").Por(3, "01").Por(5, "077")
            .Por(18, "00000001").Por(116, "00001").Por(121, "000000150050")
            .Por(395, "000003").ToString(),
    ];
}
