namespace Cnab.Tests;

using Cnab.Arquivo;
using Cnab.Layouts.Cnab240;
using Cnab.Layouts.Cnab240.Registros;
using Cnab.Modelo;
using Xunit;

/// <summary>
/// Plano de melhorias 2026-12, item 8: retorno de pagamentos com resultado
/// tipado. Fonte: "Layout Padrão Febraban 240 posições V10.9", seção 3.1
/// (Pagamentos): Registro Detalhe Segmento A (campos 01.3A-27.3A), Segmento J
/// (01.3J-21.3J), Segmento J-52, Segmento O (01.3O-16.3O) e Segmento Z —
/// Autenticação do Pagamento (01.3Z-10.3Z), mais a tabela G059. As linhas são
/// escritas à mão, posição por posição, a partir dessas tabelas; os valores
/// esperados vêm das mesmas posições, não do leitor.
/// </summary>
public class Cnab240RetornoPagamentoTests
{
    /// <summary>Retorno com um segmento A efetivado seguido do segmento Z (também usado pelo teste da CLI).</summary>
    /// <returns>Linhas do arquivo, sem delimitadores.</returns>
    internal static string[] RetornoComAEZ()
    {
        // Segmento A: 15 tipo de movimento, 16-17 instrução, 18-20 câmara,
        // 21-23 banco favorecido, 24-28 agência, 29 DV, 30-41 conta, 42 DV,
        // 43 DV ag/conta, 44-73 nome do favorecido, 74-93 seu número,
        // 94-101 data do pagamento, 102-104 moeda, 105-119 quantidade,
        // 120-134 valor do pagamento, 135-154 nosso número, 155-162 data
        // real, 163-177 valor real, 230 aviso, 231-240 ocorrências.
        var a = Linha(1, "A")
            .Por(15, "0").Por(16, "00").Por(18, "018").Por(21, "341")
            .Por(24, "01234").Por(29, "5").Por(30, "000000056789").Por(42, "1")
            .Por(44, "FORNECEDOR SINTETICO LTDA")
            .Por(74, "NF-2026-0042")
            .Por(94, "15122026")
            .Por(102, "BRL").Por(105, "000000000000000")
            .Por(120, "000000000123456")
            .Por(135, "PG20261215000001")
            .Por(155, "16122026")
            .Por(163, "000000000123400")
            .Por(230, "0")
            .Por(231, "00")
            .ToString();

        // Segmento Z: 15-78 autenticação para atender legislação (64),
        // 79-103 autenticação bancária / protocolo (25), 104-230 brancos,
        // 231-240 ocorrências.
        var z = Linha(2, "Z")
            .Por(15, "AUTENTICACAO LEGISLACAO 0123456789ABCDEF")
            .Por(79, "PROT2026121600000000042")
            .ToString();

        return Arquivo(1234.56m, a, z);
    }

    [Fact]
    public void SegmentoA_ComZ_ExpoeValorDataEAutenticacao()
    {
        var linhas = RetornoComAEZ();
        var retorno = LeitorRetorno240.Ler(EscritorDeArquivo.Montar(linhas), Bancos.BancoDoBrasil);
        var lote = Assert.Single(retorno.Lotes);
        Assert.Equal(2, lote.Itens.Count);

        var pagamento = lote.Itens[0].Pagamento;
        Assert.NotNull(pagamento);
        Assert.Equal(TipoPagamentoRetorno240.Credito, pagamento.Tipo);
        Assert.Equal("NF-2026-0042", pagamento.SeuNumero);
        Assert.Equal("PG20261215000001", pagamento.NossoNumero);
        Assert.Equal("FORNECEDOR SINTETICO LTDA", pagamento.Favorecido);
        Assert.Equal(1234.56m, pagamento.ValorPrevisto);
        Assert.Equal(1234.00m, pagamento.ValorReal);
        Assert.Equal(new DateOnly(2026, 12, 15), pagamento.DataPrevista);
        Assert.Equal(new DateOnly(2026, 12, 16), pagamento.DataEfetivacao);
        Assert.True(pagamento.Efetivado);
        Assert.Equal("PROT2026121600000000042", pagamento.Autenticacao);
        Assert.Equal("AUTENTICACAO LEGISLACAO 0123456789ABCDEF", pagamento.AutenticacaoLegislacao);
        var ocorrencia = Assert.Single(pagamento.Ocorrencias);
        Assert.Equal("00", ocorrencia.Codigo);
        Assert.Equal(FamiliaOcorrencia.Liquidacao, ocorrencia.Familia);

        // O Z continua como item próprio, sem pagamento, para preservar a
        // ordem das linhas no round-trip.
        Assert.Null(lote.Itens[1].Pagamento);
        Assert.Equal(linhas, LeitorRetorno240.EscreverLinhas(retorno));
    }

    [Fact]
    public void SegmentoA_NaoEfetivado_SemValorNemDataReais()
    {
        // P003/P004: data e valor reais só vêm preenchidos quando o lançamento
        // foi confirmado. Aqui o banco rejeitou ("AR" = valor do lançamento
        // inválido) e devolveu zeros em 155-177.
        var a = Linha(1, "A")
            .Por(15, "0").Por(16, "00").Por(18, "018").Por(21, "341")
            .Por(24, "01234").Por(29, "5").Por(30, "000000056789").Por(42, "1")
            .Por(44, "FORNECEDOR SINTETICO LTDA")
            .Por(74, "NF-2026-0043")
            .Por(94, "15122026")
            .Por(102, "BRL").Por(105, "000000000000000")
            .Por(120, "000000000000000")
            .Por(155, "00000000")
            .Por(163, "000000000000000")
            .Por(230, "0")
            .Por(231, "AR")
            .ToString();

        var linhas = Arquivo(0m, a);
        var retorno = LeitorRetorno240.Ler(EscritorDeArquivo.Montar(linhas), Bancos.BancoDoBrasil);
        var pagamento = Assert.Single(Assert.Single(retorno.Lotes).Itens).Pagamento;

        Assert.NotNull(pagamento);
        Assert.False(pagamento.Efetivado);
        Assert.Null(pagamento.ValorReal);
        Assert.Null(pagamento.DataEfetivacao);
        Assert.Null(pagamento.Autenticacao);
        var ocorrencia = Assert.Single(pagamento.Ocorrencias);
        Assert.Equal("Valor do Lançamento Inválido", ocorrencia.Descricao);
        Assert.Equal(FamiliaOcorrencia.Rejeicao, ocorrencia.Familia);
    }

    [Fact]
    public void SegmentoJ_ComJ52EZ_ExpoeValorPagoEAutenticacao()
    {
        // Segmento J: 15 tipo de movimento, 16-17 instrução, 18-61 código de
        // barras, 62-91 nome do beneficiário, 92-99 vencimento, 100-114
        // valor do título, 115-129 desconto + abatimento, 130-144 mora +
        // multa, 145-152 data do pagamento, 153-167 valor do pagamento,
        // 168-182 quantidade da moeda, 183-202 seu número, 203-222 nosso
        // número, 223-224 código da moeda, 231-240 ocorrências.
        var j = Linha(1, "J")
            .Por(15, "0").Por(16, "00")
            .Por(18, "23791999900001500501234567890123456789012345")
            .Por(62, "BENEFICIARIO SINTETICO SA")
            .Por(92, "20122026")
            .Por(100, "000000000150050")
            .Por(115, "000000000000000")
            .Por(130, "000000000000250")
            .Por(145, "18122026")
            .Por(153, "000000000150300")
            .Por(168, "000000000000000")
            .Por(183, "BOLETO-0007")
            .Por(203, "J20261218000007")
            .Por(223, "09")
            .Por(231, "00")
            .ToString();

        // J-52: 15 branco, 16-17 movimento, 18-19 "52" (G067), 20 tipo e
        // 21-35 inscrição do pagador, 36-75 nome do pagador.
        var j52 = Linha(2, "J")
            .Por(16, "00").Por(18, "52")
            .Por(20, "2").Por(21, "011222333000181")
            .Por(36, "EMPRESA TESTE LTDA")
            .Por(76, "2").Por(77, "099888777000162")
            .Por(92, "BENEFICIARIO SINTETICO SA")
            .Por(132, "0").Por(133, "000000000000000")
            .ToString();
        var z = Linha(3, "Z").Por(79, "AUT-J-0007").ToString();

        var linhas = Arquivo(1503.00m, j, j52, z);
        var retorno = LeitorRetorno240.Ler(EscritorDeArquivo.Montar(linhas), Bancos.BancoDoBrasil);
        var itens = Assert.Single(retorno.Lotes).Itens;
        Assert.Equal(3, itens.Count);

        var pagamento = itens[0].Pagamento;
        Assert.NotNull(pagamento);
        Assert.Equal(TipoPagamentoRetorno240.Titulo, pagamento.Tipo);
        Assert.Equal("BOLETO-0007", pagamento.SeuNumero);
        Assert.Equal("J20261218000007", pagamento.NossoNumero);
        Assert.Equal("BENEFICIARIO SINTETICO SA", pagamento.Favorecido);
        Assert.Equal(1503.00m, pagamento.ValorPrevisto);
        Assert.Equal(1503.00m, pagamento.ValorReal);
        Assert.Equal(new DateOnly(2026, 12, 18), pagamento.DataEfetivacao);
        Assert.Equal("AUT-J-0007", pagamento.Autenticacao);
        Assert.NotNull(pagamento.SegmentoJ);
        Assert.Equal(1500.50m, pagamento.SegmentoJ.ValorTitulo);
        Assert.Equal(2.50m, pagamento.SegmentoJ.MoraMulta);
        Assert.Equal(new DateOnly(2026, 12, 20), pagamento.SegmentoJ.DataVencimento);
        Assert.Equal("23791999900001500501234567890123456789012345", pagamento.SegmentoJ.CodigoBarras);

        // O J-52 não descreve um pagamento.
        Assert.Null(itens[1].Pagamento);
        Assert.Null(itens[2].Pagamento);
        Assert.Equal(linhas, LeitorRetorno240.EscreverLinhas(retorno));
    }

    [Fact]
    public void SegmentoO_Agendado_NaoEfetivado()
    {
        // Segmento O: 18-61 código de barras, 62-91 concessionária,
        // 92-99 vencimento, 100-107 data do pagamento, 108-122 valor do
        // pagamento, 123-142 seu número, 143-162 nosso número, 163-230
        // brancos, 231-240 ocorrências. "BD" (G059) = inclusão efetuada com
        // sucesso: agendado, ainda não pago.
        var o = Linha(1, "O")
            .Por(15, "0").Por(16, "00")
            .Por(18, "83600000001234500481002026121812345678901234")
            .Por(62, "CONCESSIONARIA DE ENERGIA")
            .Por(92, "20122026")
            .Por(100, "19122026")
            .Por(108, "000000000012345")
            .Por(123, "CONTA-LUZ-12")
            .Por(143, "O20261219000003")
            .Por(231, "BD")
            .ToString();

        var linhas = Arquivo(123.45m, o);
        var retorno = LeitorRetorno240.Ler(EscritorDeArquivo.Montar(linhas), Bancos.BancoDoBrasil);
        var pagamento = Assert.Single(Assert.Single(retorno.Lotes).Itens).Pagamento;

        Assert.NotNull(pagamento);
        Assert.Equal(TipoPagamentoRetorno240.Tributo, pagamento.Tipo);
        Assert.Equal("CONTA-LUZ-12", pagamento.SeuNumero);
        Assert.Equal("O20261219000003", pagamento.NossoNumero);
        Assert.Equal("CONCESSIONARIA DE ENERGIA", pagamento.Favorecido);
        Assert.Equal(123.45m, pagamento.ValorPrevisto);
        Assert.Equal(new DateOnly(2026, 12, 19), pagamento.DataPrevista);
        Assert.False(pagamento.Efetivado);
        Assert.Null(pagamento.ValorReal);
        Assert.Null(pagamento.DataEfetivacao);
        Assert.Equal("Inclusão Efetuada com Sucesso", Assert.Single(pagamento.Ocorrencias).Descricao);
        Assert.Equal(new DateOnly(2026, 12, 20), pagamento.SegmentoO!.DataVencimento);
    }

    [Fact]
    public void OcorrenciaPagamento_02_EhCancelamentoDaG059ENaoEntradaConfirmada()
    {
        // G059: "02" = crédito ou débito cancelado pelo pagador/credor. Na
        // tabela de cobrança (C044) "02" é "entrada confirmada"; o leitor
        // usava a C044 primeiro também nos segmentos de pagamento.
        var a = Linha(1, "A")
            .Por(15, "0").Por(16, "00").Por(18, "018").Por(21, "341")
            .Por(24, "01234").Por(29, "5").Por(30, "000000056789").Por(42, "1")
            .Por(94, "15122026").Por(120, "000000000010000")
            .Por(231, "02")
            .ToString();

        var linhas = Arquivo(100m, a);
        var item = Assert.Single(Assert.Single(LeitorRetorno240
            .Ler(EscritorDeArquivo.Montar(linhas), Bancos.BancoDoBrasil).Lotes).Itens);

        var ocorrencia = Assert.Single(item.OcorrenciasPagamento);
        Assert.Equal(FamiliaOcorrencia.Cancelamento, ocorrencia.Familia);
        Assert.Equal(ocorrencia, Assert.Single(item.Pagamento!.Ocorrencias));
    }

    private static Milestone3Fixtures.LinhaCnab Linha(int sequencial, string segmento) =>
        Milestone3Fixtures.NovaLinha240()
            .Por(1, "001").Por(4, "0001").Por(8, "3")
            .Por(9, sequencial.ToString("00000", System.Globalization.CultureInfo.InvariantCulture))
            .Por(14, segmento);

    private static string[] Arquivo(decimal soma, params string[] segmentos)
    {
        var header = Milestone3Fixtures.NovaLinha240()
            .Por(1, "001").Por(4, "0000").Por(8, "0").Por(18, "2").Por(19, "11222333000181")
            .Por(53, "00000").Por(59, "000000000000")
            .Por(152, "000000").Por(158, "000000")
            .Por(73, "EMPRESA TESTE LTDA").Por(103, "BANCO DO BRASIL")
            .Por(143, "2").Por(144, "16122026").Por(164, "103").Por(167, "01600").ToString();
        var headerLote = Milestone3Fixtures.NovaLinha240()
            .Por(1, "001").Por(4, "0001").Por(8, "1").Por(9, "C").Por(10, "20")
            .Por(12, "41").Por(14, "046").Por(18, "2").Por(19, "11222333000181")
            .Por(53, "00000").Por(59, "000000000000")
            .Por(74, "EMPRESA TESTE LTDA").Por(173, "00000").Por(192, "16122026")
            .Por(213, "00000").Por(223, "00").ToString();
        var trailerLote = RegistroCnab<TrailerLotePagamento240>.Escrever(new TrailerLotePagamento240
        {
            Banco = 1,
            Lote = 1,
            TipoRegistro = 5,
            QuantidadeRegistros = segmentos.Length + 2,
            SomatoriaValores = soma,
        });
        var trailerArquivo = RegistroCnab<TrailerArquivo240>.Escrever(new TrailerArquivo240
        {
            Banco = 1,
            Lote = 9999,
            TipoRegistro = 9,
            QuantidadeLotes = 1,
            QuantidadeRegistros = segmentos.Length + 4,
        });
        return [header, headerLote, .. segmentos, trailerLote, trailerArquivo];
    }
}
