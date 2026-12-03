namespace Cnab.Tests;

using Cnab.Bancos;
using Cnab.Layouts.Cnab400;
using Cnab.Modelo;
using Xunit;

/// <summary>
/// Posições e valores fixos da remessa CNAB 400, extraídos dos manuais
/// oficiais citados em docs/layouts.md (Itaú, Bradesco, Sicredi e Inter).
/// </summary>
public class Cnab400RemessaTests
{
    [Theory]
    [InlineData(341, 4)]
    [InlineData(237, 3)]
    [InlineData(748, 3)]
    [InlineData(77, 3)]
    [InlineData(1, 4)]
    public void Remessa_TemLinhasDe400PosicoesENumeroSequencial(int codigo, int quantidadeLinhas)
    {
        var linhas = GeradorRemessa400.GerarLinhas(Milestone3Fixtures.Remessa400(Bancos.Obter(codigo)));
        Assert.Equal(quantidadeLinhas, linhas.Count);
        Assert.All(linhas, linha => Assert.Equal(400, linha.Length));
        Assert.Equal("9", linhas[^1][..1]);
    }

    [Fact]
    public void RemessaItau_UsaAgencia4Conta5Carteira3ENossoNumero8()
    {
        var l = GeradorRemessa400.GerarLinhas(Milestone3Fixtures.Remessa400(Bancos.Itau));
        Assert.Equal("0", l[0][..1]);
        Assert.Equal("1", l[0].Substring(1, 1));
        Assert.Equal("REMESSA", l[0].Substring(2, 7));
        Assert.Equal("COBRANCA", l[0].Substring(11, 15).TrimEnd());
        Assert.Equal("341", l[0].Substring(76, 3));
        Assert.Equal("BANCO ITAU SA", l[0].Substring(79, 15).TrimEnd());
        Assert.Equal("201126", l[0].Substring(94, 6));
        Assert.Equal("000001", l[0].Substring(394, 6));

        Assert.Equal("1", l[1][..1]);
        Assert.Equal("98712345", l[1].Substring(62, 8));
        Assert.Equal("109", l[1].Substring(83, 3));
        Assert.Equal("I", l[1].Substring(107, 1));
        Assert.Equal("01", l[1].Substring(108, 2));
        Assert.Equal("201226", l[1].Substring(120, 6));
        Assert.Equal("0000000150050", l[1].Substring(126, 13));

        Assert.Equal("2", l[2][..1]);
        Assert.Equal("2", l[2].Substring(1, 1));
        Assert.Equal("000004", l[3].Substring(394, 6));
    }

    [Fact]
    public void RemessaBradesco_UsaCarteira3Agencia5Conta7ENossoNumeroComDV()
    {
        var l = GeradorRemessa400.GerarLinhas(Milestone3Fixtures.Remessa400(Bancos.Bradesco));
        Assert.Equal("REMESSA", l[0].Substring(2, 7));
        Assert.Equal("237", l[0].Substring(76, 3));
        Assert.Equal("BRADESCO", l[0].Substring(79, 15).TrimEnd());
        Assert.Equal("MX", l[0].Substring(108, 2));
        Assert.Equal("0000001", l[0].Substring(110, 7));

        Assert.Equal("019", l[1].Substring(21, 3));
        Assert.Equal("00057", l[1].Substring(24, 5));
        Assert.Equal("0012345", l[1].Substring(29, 7));
        var nn = Bradesco.ComporNossoNumero("19", "00098712345");
        Assert.Equal(nn, l[1].Substring(70, 12));
        Assert.Equal("01", l[1].Substring(108, 2));
        Assert.Equal("0000000150050", l[1].Substring(126, 13));
    }

    [Fact]
    public void RemessaSicredi_UsaLiteralSicrediDataAnsiENossoNumero9()
    {
        var l = GeradorRemessa400.GerarLinhas(Milestone3Fixtures.Remessa400(Bancos.Sicredi));
        Assert.Equal("REMESSA", l[0].Substring(2, 7));
        Assert.Equal("COBRANCA", l[0].Substring(11, 8));
        Assert.Equal("00623", l[0].Substring(26, 5));
        Assert.Equal("748", l[0].Substring(76, 3));
        Assert.Equal("SICREDI", l[0].Substring(79, 15).TrimEnd());
        Assert.Equal("20261120", l[0].Substring(94, 8));
        Assert.Equal("0000001", l[0].Substring(110, 7));
        Assert.Equal("2.00", l[0].Substring(390, 4));

        Assert.Equal("A", l[1].Substring(1, 1));
        // Plano de melhorias 2026-12, item 5: a base de 8 dígitos recebe o DV
        // (módulo 11 sobre cooperativa 0165 + posto 02 + beneficiário 00623 +
        // nosso número, pesos 2-9 da direita; o mesmo algoritmo reproduz o
        // vetor oficial 07200003-1). 0165 02 00623 98712345 → DV 9. A asserção
        // antiga aceitava "098712345", nosso número sem DV.
        Assert.Equal("987123459", l[1].Substring(47, 9));
        Assert.Equal("01", l[1].Substring(108, 2));
        Assert.Equal("NF000001", l[1].Substring(110, 10).TrimEnd());
        Assert.Equal("0000000150050", l[1].Substring(126, 13));
        Assert.Equal("9", l[2][..1]);
        Assert.Equal("1", l[2].Substring(1, 1));
        Assert.Equal("748", l[2].Substring(2, 3));
    }

    [Fact]
    public void RemessaInter_UsaCarteira112Agencia00001ELiteralINTER()
    {
        var l = GeradorRemessa400.GerarLinhas(Milestone3Fixtures.Remessa400(Bancos.Inter));
        Assert.Equal("077", l[0].Substring(76, 3));
        Assert.Equal("INTER", l[0].Substring(79, 15).TrimEnd());
        Assert.Equal("0000001", l[0].Substring(110, 7));

        Assert.Equal("112", l[1].Substring(20, 3));
        Assert.Equal("0001", l[1].Substring(23, 4));
        Assert.Equal("00098712345", l[1].Substring(89, 11));
        Assert.Equal("01", l[1].Substring(108, 2));
        Assert.Equal("201226", l[1].Substring(120, 6));
        Assert.Equal("0000000150050", l[1].Substring(126, 13));
        Assert.Equal("01", l[1].Substring(220, 2));
        Assert.Equal("000001", l[2].Substring(1, 6));
    }

    [Fact]
    public void Remessa_RejeitaBancoSemLayout400()
    {
        // Plano de melhorias 2026-12, item 11: o BB ganhou remessa CNAB 400
        // (convênio de 7 dígitos); o banco sem layout passou a ser o Santander.
        Assert.Throws<ArgumentException>(() =>
            GeradorRemessa400.GerarLinhas(Milestone3Fixtures.Remessa400(Bancos.Santander)));
    }

    // ------------------------------------------------------------------
    // Plano de melhorias 2026-12, item 1: CPF/CNPJ do pagador numérico.
    // Itaú CNAB 400 (janeiro/2017), registro detalhe: 221-234 "Nº de
    // inscrição do pagador (CPF/CNPJ)" picture 9(14). Inter CNAB 400 V2.2
    // (26/08/2024), seção 4.2 item 35: 223-236 Num(14), "caso CPF, completar
    // com zeros à esquerda". Bradesco e Sicredi: manuais indisponíveis para
    // download nesta revisão; o valor esperado é o que o BoletoNetCore
    // 3.0.1.562 escreve para o mesmo pagador (ver tests/Cnab.CrossCheck.Tests).
    // ------------------------------------------------------------------
    [Theory]
    [InlineData(341, 220)]
    [InlineData(237, 220)]
    [InlineData(748, 220)]
    [InlineData(77, 222)]
    public void PagadorCpf_ZeroPaddedNumeric(int banco, int inicio)
    {
        var detalhe = GeradorRemessa400.GerarLinhas(Milestone3Fixtures.Remessa400(Bancos.Obter(banco)))[1];
        Assert.Equal("00011144477735", detalhe.Substring(inicio, 14));
    }

    [Theory]
    [InlineData(341, 220)]
    [InlineData(237, 220)]
    [InlineData(748, 220)]
    [InlineData(77, 222)]
    public void PagadorCnpj_PermaneceComQuatorzeDigitos(int banco, int inicio)
    {
        var remessa = Milestone3Fixtures.Remessa400(Bancos.Obter(banco));
        var titulo = remessa.Titulos[0];
        remessa = remessa with
        {
            Titulos =
            [
                titulo with
                {
                    Pagador = titulo.Pagador with { Documento = new DocumentoFiscal("00000000000191") },
                },
            ],
        };
        var detalhe = GeradorRemessa400.GerarLinhas(remessa)[1];
        Assert.Equal("00000000000191", detalhe.Substring(inicio, 14));
    }

    [Theory]
    [InlineData("341_cobranca_400.rem", 220)]
    [InlineData("237_cobranca_400.rem", 220)]
    [InlineData("748_cobranca_400.rem", 220)]
    [InlineData("077_cobranca_400.rem", 222)]
    public void Golden400_CpfDoPagadorNumerico(string arquivo, int inicio)
    {
        // Bytes literais do golden (editados à mão a partir do manual), para
        // que uma regeneração do golden não esconda uma regressão do item 1.
        var linhas = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Golden", arquivo))
            .Split("\r\n");
        Assert.Equal("00011144477735", linhas[1].Substring(inicio, 14));
    }

    [Fact]
    public void Bradesco_CondicaoEmissao_DefaultsTo2()
    {
        // Posição 93 do registro 1 do Bradesco: 1 = banco emite, 2 = cliente
        // emite. PARCIAL: o manual 4008.524.0121 não pôde ser baixado nesta
        // revisão (HTTP 403); o valor 2 é o que o BoletoNetCore 3.0.1.562 grava
        // para boletos emitidos pela empresa.
        var remessa = Milestone3Fixtures.Remessa400(Bancos.Bradesco);
        Assert.Equal(2, remessa.CondicaoEmissaoBradesco);
        Assert.Equal('2', GeradorRemessa400.GerarLinhas(remessa)[1][92]);
        Assert.Equal('1', GeradorRemessa400.GerarLinhas(remessa with { CondicaoEmissaoBradesco = 1 })[1][92]);
        Assert.Throws<ArgumentOutOfRangeException>(
            () => GeradorRemessa400.GerarLinhas(remessa with { CondicaoEmissaoBradesco = 0 }));
    }

    // ------------------------------------------------------------------
    // Item 2: juros percentuais convertidos em R$ por dia nos bancos cujo
    // campo 161-173 é "valor de mora por dia de atraso" (Itaú, nota 12;
    // Bradesco). Título de R$ 1.500,50:
    //   2% a.m.   → 1500,50 × 2 / 100 / 30 = 1,000333… → R$ 1,00
    //   0,1% a.d. → 1500,50 × 0,1 / 100    = 1,5005    → R$ 1,50 (afastado de zero: 1,5005 → 1,50)
    //   R$ 0,50/dia → 0,50
    // ------------------------------------------------------------------
    [Theory]
    [InlineData(341, TipoJuros.PercentualMensal, "2", "0000000000100")]
    [InlineData(237, TipoJuros.PercentualMensal, "2", "0000000000100")]
    [InlineData(341, TipoJuros.PercentualDiario, "0.1", "0000000000150")]
    [InlineData(237, TipoJuros.PercentualDiario, "0.1", "0000000000150")]
    [InlineData(341, TipoJuros.ValorDiario, "0.50", "0000000000050")]
    [InlineData(237, TipoJuros.ValorDiario, "0.50", "0000000000050")]
    public void JurosPercentualMensal_ConvertidoParaValorDiario(int banco, TipoJuros tipo, string valor, string esperado)
    {
        var detalhe = GeradorRemessa400.GerarLinhas(ComJuros(banco, tipo, valor))[1];
        Assert.Equal(esperado, detalhe.Substring(160, 13));
    }

    [Theory]
    [InlineData(TipoJuros.PercentualMensal, "2", "2", "0000000000000", "0200")]
    [InlineData(TipoJuros.PercentualDiario, "0.1", "1", "0000000000150", "0000")]
    [InlineData(TipoJuros.ValorDiario, "0.50", "1", "0000000000050", "0000")]
    public void Inter_JurosUsaCodigoDoManual(TipoJuros tipo, string valor, string codigo, string valorDia, string taxa)
    {
        // Inter CNAB 400 V2.2, seção 4.2, itens 25-27: 160 = "1" valor fixo por
        // dia (161-173) ou "2" taxa mensal pro rata (174-177, 2 decimais). O
        // Inter publica código para taxa mensal, então ela não é convertida.
        var detalhe = GeradorRemessa400.GerarLinhas(ComJuros(77, tipo, valor))[1];
        Assert.Equal(codigo, detalhe.Substring(159, 1));
        Assert.Equal(valorDia, detalhe.Substring(160, 13));
        Assert.Equal(taxa, detalhe.Substring(173, 4));
    }

    private static Remessa400 ComJuros(int banco, TipoJuros tipo, string valor)
    {
        var remessa = Milestone3Fixtures.Remessa400(Bancos.Obter(banco));
        var titulo = remessa.Titulos[0] with
        {
            Juros = new Juros
            {
                Tipo = tipo,
                Valor = decimal.Parse(valor, System.Globalization.CultureInfo.InvariantCulture),
                DataInicio = new DateOnly(2026, 12, 21),
            },
        };
        return remessa with { Titulos = [titulo] };
    }

    // Plano de melhorias 2026-12, item 10: o sequencial do registro (395-400)
    // tem 6 dígitos; header + 999998 títulos + trailer já passam de 999999.
    [Fact]
    public void RemessaAcimaDoLimiteDeRegistros_MensagemClara()
    {
        var remessa = Milestone3Fixtures.Remessa400(Bancos.Itau);
        remessa = remessa with { Titulos = Enumerable.Repeat(remessa.Titulos[0], 999_998).ToList() };

        var erro = Assert.Throws<ArgumentException>(() => GeradorRemessa400.GerarLinhas(remessa));
        Assert.Contains("999999", erro.Message, StringComparison.Ordinal);
    }
}
