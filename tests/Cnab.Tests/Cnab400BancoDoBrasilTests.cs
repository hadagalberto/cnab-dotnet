namespace Cnab.Tests;

using System.Text;
using Cnab.Layouts.Cnab400;
using Cnab.Modelo;
using Xunit;

/// <summary>
/// Plano de melhorias 2026-12, item 11: remessa CNAB 400 do Banco do Brasil
/// com convênio de 7 dígitos. Os valores esperados são literais tirados do
/// manual "Layout de Arquivo Remessa CNAB400" (Soluções em Recebimentos —
/// Cobrança Integrada BB, CBR641, março/2018), registros 0, 7, 5 (multa) e 9
/// e notas citadas em cada teste. Posições do manual são base 1; os índices
/// de <c>Substring</c> são base 0.
/// </summary>
public class Cnab400BancoDoBrasilTests
{
    [Fact]
    public void BancoDoBrasil_Convenio7_RemessaByteExata()
    {
        // Fixture preenchida a partir da tabela dos registros 0, 7, 5/99 e 9 do CBR641 Pos7.
        // https://www.bb.com.br/docs/pub/emp/empl/dwn/Doc2627CBR641Pos7.pdf
        var esperado = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Golden", "001_cobranca_400.rem"));
        var conteudo = GeradorRemessa400.Gerar(Milestone3Fixtures.Remessa400(Bancos.BancoDoBrasil));
        Assert.Equal(esperado, Encoding.Latin1.GetBytes(conteudo));
    }

    [Fact]
    public void BancoDoBrasil_Convenio7_CamposDoManual()
    {
        var l = GeradorRemessa400.GerarLinhas(Milestone3Fixtures.Remessa400(Bancos.BancoDoBrasil));

        Assert.Equal(4, l.Count);
        Assert.All(l, linha => Assert.Equal(400, linha.Length));

        // Registro header (página 4).
        var h = l[0];
        Assert.Equal("0", Pos(h, 1, 1));
        Assert.Equal("1", Pos(h, 2, 2));
        Assert.Equal("REMESSA", Pos(h, 3, 9));
        Assert.Equal("01", Pos(h, 10, 11));
        Assert.Equal("COBRANCA", Pos(h, 12, 19));
        Assert.Equal(new string(' ', 7), Pos(h, 20, 26));
        Assert.Equal("0057", Pos(h, 27, 30));
        Assert.Equal("0", Pos(h, 31, 31));
        Assert.Equal("00012345", Pos(h, 32, 39));
        Assert.Equal("7", Pos(h, 40, 40));
        Assert.Equal("000000", Pos(h, 41, 46));
        Assert.Equal("EMPRESA TESTE LTDA".PadRight(30), Pos(h, 47, 76));
        Assert.Equal("001BANCODOBRASIL  ", Pos(h, 77, 94));
        Assert.Equal("201126", Pos(h, 95, 100));
        Assert.Equal("0000001", Pos(h, 101, 107));
        Assert.Equal(new string(' ', 22), Pos(h, 108, 129));
        Assert.Equal("1234567", Pos(h, 130, 136));
        Assert.Equal(new string(' ', 258), Pos(h, 137, 394));
        Assert.Equal("000001", Pos(h, 395, 400));

        // Registro detalhe 7 (páginas 5 e 6).
        var d = l[1];
        Assert.Equal("7", Pos(d, 1, 1));
        Assert.Equal("02", Pos(d, 2, 3));
        Assert.Equal("00000000000191", Pos(d, 4, 17));
        Assert.Equal("0057", Pos(d, 18, 21));
        Assert.Equal("0", Pos(d, 22, 22));
        Assert.Equal("00012345", Pos(d, 23, 30));
        Assert.Equal("7", Pos(d, 31, 31));
        Assert.Equal("1234567", Pos(d, 32, 38));
        Assert.Equal("NF000001".PadRight(25), Pos(d, 39, 63));

        // Nota 06, carteira 17 com numeração pela empresa: convênio em 64-70
        // e sequencial de 10 dígitos em 71-80, sem DV.
        Assert.Equal("1234567" + "0098712345", Pos(d, 64, 80));
        Assert.Equal("0000", Pos(d, 81, 84));
        Assert.Equal("   ", Pos(d, 85, 87));
        Assert.Equal(" ", Pos(d, 88, 88));
        Assert.Equal("   ", Pos(d, 89, 91));
        Assert.Equal("019", Pos(d, 92, 94));
        Assert.Equal("0", Pos(d, 95, 95));
        Assert.Equal("000000", Pos(d, 96, 101));

        // Nota 24: brancos = modalidade simples.
        Assert.Equal("     ", Pos(d, 102, 106));
        Assert.Equal("17", Pos(d, 107, 108));
        Assert.Equal("01", Pos(d, 109, 110));
        Assert.Equal("NF000001  ", Pos(d, 111, 120));
        Assert.Equal("201226", Pos(d, 121, 126));
        Assert.Equal("0000000150050", Pos(d, 127, 139));
        Assert.Equal("001", Pos(d, 140, 142));
        Assert.Equal("0000", Pos(d, 143, 146));

        // Nota 07: 01 = duplicata mercantil.
        Assert.Equal("01", Pos(d, 148, 149));
        Assert.Equal("N", Pos(d, 150, 150));
        Assert.Equal("201126", Pos(d, 151, 156));

        // Nota 09: 00 = ausência de instruções.
        Assert.Equal("00", Pos(d, 157, 158));
        Assert.Equal("00", Pos(d, 159, 160));

        // R$ 0,50 por dia de atraso, 9(11)v99.
        Assert.Equal("0000000000050", Pos(d, 161, 173));
        Assert.Equal("000000", Pos(d, 174, 179));
        Assert.Equal(new string('0', 13), Pos(d, 180, 192));
        Assert.Equal(new string('0', 13), Pos(d, 193, 205));
        Assert.Equal(new string('0', 13), Pos(d, 206, 218));
        Assert.Equal("01", Pos(d, 219, 220));
        Assert.Equal("00011144477735", Pos(d, 221, 234));
        Assert.Equal("PAGADOR TESTE LTDA".PadRight(37), Pos(d, 235, 271));
        Assert.Equal("   ", Pos(d, 272, 274));
        Assert.Equal("RUA DAS FLORES".PadRight(40), Pos(d, 275, 314));
        Assert.Equal("CENTRO".PadRight(12), Pos(d, 315, 326));
        Assert.Equal("70000000", Pos(d, 327, 334));
        Assert.Equal("BRASILIA".PadRight(15), Pos(d, 335, 349));
        Assert.Equal("DF", Pos(d, 350, 351));
        Assert.Equal(new string(' ', 40), Pos(d, 352, 391));
        Assert.Equal("  ", Pos(d, 392, 393));
        Assert.Equal(" ", Pos(d, 394, 394));
        Assert.Equal("000002", Pos(d, 395, 400));

        // Registro 5, multa (página 7; notas 15 a 17): código 2 = percentual,
        // 2,00% a partir de 21/12/2026.
        var m = l[2];
        Assert.Equal("5", Pos(m, 1, 1));
        Assert.Equal("99", Pos(m, 2, 3));
        Assert.Equal("2", Pos(m, 4, 4));
        Assert.Equal("211226", Pos(m, 5, 10));
        Assert.Equal("000000000200", Pos(m, 11, 22));
        Assert.Equal("000", Pos(m, 23, 25));
        Assert.Equal(new string(' ', 369), Pos(m, 26, 394));
        Assert.Equal("000003", Pos(m, 395, 400));

        // Registro trailer (página 8).
        var t = l[3];
        Assert.Equal("9", Pos(t, 1, 1));
        Assert.Equal(new string(' ', 393), Pos(t, 2, 394));
        Assert.Equal("000004", Pos(t, 395, 400));
    }

    [Fact]
    public void BancoDoBrasil_MultaEmValor_UsaCodigo1()
    {
        // Nota 15: '1' = Valor, '2' = Percentual.
        var remessa = ComTitulo(t => t with
        {
            Multa = new Multa { Tipo = TipoMulta.Valor, Valor = 12.34m, DataInicio = new DateOnly(2026, 12, 21) },
        });

        var m = GeradorRemessa400.GerarLinhas(remessa)[2];

        Assert.Equal("1", Pos(m, 4, 4));
        Assert.Equal("000000001234", Pos(m, 11, 22));
    }

    [Fact]
    public void BancoDoBrasil_SemMulta_NaoGeraRegistro5()
    {
        var l = GeradorRemessa400.GerarLinhas(ComTitulo(t => t with { Multa = null }));

        Assert.Equal(3, l.Count);
        Assert.Equal("7", Pos(l[1], 1, 1));
        Assert.Equal("9", Pos(l[2], 1, 1));
        Assert.Equal("000003", Pos(l[2], 395, 400));
    }

    [Fact]
    public void BancoDoBrasil_DescontoEAbatimento_Notas11E31()
    {
        // Nota 11 (a): data limite do desconto em 174-179 (DDMMAA) e valor em
        // 180-192 com duas casas decimais. Nota 31: abatimento em 206-218.
        var remessa = ComTitulo(t => t with
        {
            Desconto = new Desconto { Valor = 10.00m, DataLimite = new DateOnly(2026, 12, 10) },
            Abatimento = 5.00m,
        });

        var d = GeradorRemessa400.GerarLinhas(remessa)[1];

        Assert.Equal("101226", Pos(d, 174, 179));
        Assert.Equal("0000000001000", Pos(d, 180, 192));
        Assert.Equal(new string('0', 13), Pos(d, 193, 205));
        Assert.Equal("0000000000500", Pos(d, 206, 218));
    }

    [Fact]
    public void BancoDoBrasil_ConvenioLiderDiferente_VaiSoNoHeader()
    {
        // Nota 04: convênio líder no header (130-136); o convênio de cobrança
        // do título fica no detalhe (32-38).
        var remessa = Milestone3Fixtures.Remessa400(Bancos.BancoDoBrasil) with { ConvenioLiderBb = "7654321" };

        var l = GeradorRemessa400.GerarLinhas(remessa);

        Assert.Equal("7654321", Pos(l[0], 130, 136));
        Assert.Equal("1234567", Pos(l[1], 32, 38));
    }

    // Nota 09, comando 01: códigos próprios para 10, 15, 20, 25, 30 e 45
    // dias corridos; "06" com o prazo em 392-393 para 6 a 29, 35 ou 40 dias
    // (nota 12); "07" não protestar; "00" ausência de instruções.
    [Theory]
    [InlineData(null, 0, "00", "  ")]
    [InlineData(TipoProtesto.Nenhum, 0, "07", "  ")]
    [InlineData(TipoProtesto.ProtestarDiasCorridos, 10, "10", "  ")]
    [InlineData(TipoProtesto.ProtestarDiasCorridos, 15, "15", "  ")]
    [InlineData(TipoProtesto.ProtestarDiasCorridos, 45, "45", "  ")]
    [InlineData(TipoProtesto.ProtestarDiasCorridos, 6, "06", "06")]
    [InlineData(TipoProtesto.ProtestarDiasCorridos, 29, "06", "29")]
    [InlineData(TipoProtesto.ProtestarDiasCorridos, 35, "06", "35")]
    [InlineData(TipoProtesto.ProtestarDiasCorridos, 40, "06", "40")]
    public void BancoDoBrasil_Protesto_InstrucaoENumeroDeDias(TipoProtesto? tipo, int dias, string instrucao, string prazo)
    {
        var remessa = ComTitulo(t => t with
        {
            Protesto = tipo is { } valor ? new Protesto { Tipo = valor, Dias = dias } : null,
        });

        var d = GeradorRemessa400.GerarLinhas(remessa)[1];

        Assert.Equal(instrucao, Pos(d, 157, 158));
        Assert.Equal(prazo, Pos(d, 392, 393));
    }

    [Theory]
    [InlineData(TipoProtesto.ProtestarDiasCorridos, 5)]
    [InlineData(TipoProtesto.ProtestarDiasCorridos, 31)]
    [InlineData(TipoProtesto.ProtestarDiasCorridos, 50)]
    [InlineData(TipoProtesto.NegativarDiasCorridos, 30)]
    public void BancoDoBrasil_ProtestoSemInstrucaoNoManual_Falha(TipoProtesto tipo, int dias)
    {
        var remessa = ComTitulo(t => t with { Protesto = new Protesto { Tipo = tipo, Dias = dias } });

        Assert.Throws<ArgumentException>(() => GeradorRemessa400.GerarLinhas(remessa));
    }

    [Fact]
    public void BancoDoBrasil_SacadorCnpj_Nota13()
    {
        // Nota 13 (c), CNPJ: nome em 352-372, espaço em 373, "CNPJ" em
        // 374-377 e o número em 378-391; indicativo "A" em 88.
        var remessa = ComTitulo(t => t with
        {
            SacadorAvalista = new SacadorAvalista
            {
                Nome = "EMITENTE ORIGINAL COMERCIO LTDA",
                Documento = new DocumentoFiscal("00000000000191"),
            },
        });

        var d = GeradorRemessa400.GerarLinhas(remessa)[1];

        Assert.Equal("A", Pos(d, 88, 88));
        Assert.Equal("EMITENTE ORIGINAL COM", Pos(d, 352, 372));
        Assert.Equal(" ", Pos(d, 373, 373));
        Assert.Equal("CNPJ", Pos(d, 374, 377));
        Assert.Equal("00000000000191", Pos(d, 378, 391));
    }

    [Fact]
    public void BancoDoBrasil_SacadorCpf_Nota13()
    {
        // Nota 13 (c), CPF: nome em 352-376, espaço em 377, "CPF" em 378-380
        // e o número em 381-391.
        var remessa = ComTitulo(t => t with
        {
            SacadorAvalista = new SacadorAvalista
            {
                Nome = "MARIA",
                Documento = new DocumentoFiscal("11144477735"),
            },
        });

        var d = GeradorRemessa400.GerarLinhas(remessa)[1];

        Assert.Equal("A", Pos(d, 88, 88));
        Assert.Equal("MARIA".PadRight(25), Pos(d, 352, 376));
        Assert.Equal(" ", Pos(d, 377, 377));
        Assert.Equal("CPF", Pos(d, 378, 380));
        Assert.Equal("11144477735", Pos(d, 381, 391));
    }

    [Fact]
    public void BancoDoBrasil_SemSacador_InstrucoesVaoParaObservacoes()
    {
        // Nota 13 (a): indicativo em branco, mensagem livre em 352-391.
        var remessa = ComTitulo(t => t with { Instrucoes = ["NAO RECEBER APOS 30 DIAS"] });

        var d = GeradorRemessa400.GerarLinhas(remessa)[1];

        Assert.Equal(" ", Pos(d, 88, 88));
        Assert.Equal("NAO RECEBER APOS 30 DIAS".PadRight(40), Pos(d, 352, 391));
    }

    // Nota 06 (a): carteiras 11, 31 e 51 preenchem o nosso número com zeros.
    [Theory]
    [InlineData("11")]
    [InlineData("31")]
    [InlineData("51")]
    public void BancoDoBrasil_Carteiras11_31_51_NossoNumeroZerado(string carteira)
    {
        var zerado = GeradorRemessa400.GerarLinhas(ComTitulo(t => t with { Carteira = carteira, NossoNumero = "0" }))[1];
        Assert.Equal(new string('0', 17), Pos(zerado, 64, 80));
        Assert.Equal(carteira, Pos(zerado, 107, 108));

        Assert.Throws<ArgumentException>(() =>
            GeradorRemessa400.GerarLinhas(ComTitulo(t => t with { Carteira = carteira, NossoNumero = "123" })));
    }

    [Fact]
    public void BancoDoBrasil_Carteira17_NumeracaoPeloBanco_Zeros()
    {
        // Nota 06 (b) I: numeração a cargo do banco = zeros.
        var d = GeradorRemessa400.GerarLinhas(ComTitulo(t => t with { NossoNumero = "00000000000000000" }))[1];

        Assert.Equal(new string('0', 17), Pos(d, 64, 80));
    }

    [Fact]
    public void BancoDoBrasil_NossoNumero17Digitos_DeveComecarComConvenio()
    {
        var aceito = GeradorRemessa400.GerarLinhas(ComTitulo(t => t with { NossoNumero = "12345670000000042" }))[1];
        Assert.Equal("12345670000000042", Pos(aceito, 64, 80));

        Assert.Throws<ArgumentException>(() =>
            GeradorRemessa400.GerarLinhas(ComTitulo(t => t with { NossoNumero = "76543210000000042" })));
    }

    [Theory]
    [InlineData("123456")] // convênio de 6 dígitos usa outro leiaute (CBR643)
    [InlineData("0123456")]
    [InlineData("")]
    public void BancoDoBrasil_ConvenioForaDe7Digitos_Falha(string convenio)
    {
        var remessa = Milestone3Fixtures.Remessa400(Bancos.BancoDoBrasil) with { ConvenioBb = convenio };

        Assert.Throws<ArgumentException>(() => GeradorRemessa400.GerarLinhas(remessa));
    }

    [Theory]
    [InlineData("000")]
    [InlineData("")]
    public void BancoDoBrasil_SemVariacaoDaCarteira_Falha(string variacao)
    {
        var remessa = Milestone3Fixtures.Remessa400(Bancos.BancoDoBrasil) with { VariacaoCarteiraBb = variacao };

        Assert.Throws<ArgumentException>(() => GeradorRemessa400.GerarLinhas(remessa));
    }

    [Theory]
    [InlineData("18")]
    [InlineData("109")]
    public void BancoDoBrasil_CarteiraForaDaNota25_Falha(string carteira)
    {
        Assert.Throws<ArgumentException>(() =>
            GeradorRemessa400.GerarLinhas(ComTitulo(t => t with { Carteira = carteira })));
    }

    [Fact]
    public void BancoDoBrasil_SemDvDaConta_Falha()
    {
        var remessa = Milestone3Fixtures.Remessa400(Bancos.BancoDoBrasil);
        remessa = remessa with
        {
            Cedente = remessa.Cedente with { Conta = remessa.Cedente.Conta with { DvConta = string.Empty } },
        };

        Assert.Throws<ArgumentException>(() => GeradorRemessa400.GerarLinhas(remessa));
    }

    // Nota 07: 02 nota promissória, 05 recibo, 08 letra de câmbio, 12
    // duplicata de serviço, 13 nota de débito; não há código para "outros".
    [Theory]
    [InlineData(EspecieDocumento.NotaPromissoria, "02")]
    [InlineData(EspecieDocumento.Recibo, "05")]
    [InlineData(EspecieDocumento.LetraCambio, "08")]
    [InlineData(EspecieDocumento.DuplicataServicoIndicacao, "12")]
    [InlineData(EspecieDocumento.NotaDebito, "13")]
    public void BancoDoBrasil_EspecieDaNota07(EspecieDocumento especie, string codigo)
    {
        var d = GeradorRemessa400.GerarLinhas(ComTitulo(t => t with { Especie = especie }))[1];

        Assert.Equal(codigo, Pos(d, 148, 149));
    }

    [Fact]
    public void BancoDoBrasil_EspecieSemCodigo_Falha()
    {
        Assert.Throws<ArgumentException>(() =>
            GeradorRemessa400.GerarLinhas(ComTitulo(t => t with { Especie = EspecieDocumento.Outros })));
    }

    // Itaú CNAB 400 (janeiro/2017), nota 10 "Espécie", posições 148-149:
    // 01 duplicata mercantil, 02 nota promissória, 03 nota de seguro, 05
    // recibo, 08 duplicata de serviço, 09 letra de câmbio, 13 nota de
    // débitos, 99 diversos. Antes deste item o Itaú usava a tabela genérica
    // Codigos400.Especies (nota promissória saía 03).
    [Theory]
    [InlineData(EspecieDocumento.DuplicataMercantilIndicacao, "01")]
    [InlineData(EspecieDocumento.NotaPromissoria, "02")]
    [InlineData(EspecieDocumento.NotaSeguros, "03")]
    [InlineData(EspecieDocumento.Recibo, "05")]
    [InlineData(EspecieDocumento.DuplicataServicoIndicacao, "08")]
    [InlineData(EspecieDocumento.LetraCambio, "09")]
    [InlineData(EspecieDocumento.NotaDebito, "13")]
    [InlineData(EspecieDocumento.Outros, "99")]
    public void Itau_EspecieDaNota10(EspecieDocumento especie, string codigo)
    {
        var remessa = Milestone3Fixtures.Remessa400(Bancos.Itau);
        remessa = remessa with { Titulos = [remessa.Titulos[0] with { Especie = especie }] };

        var d = GeradorRemessa400.GerarLinhas(remessa)[1];

        Assert.Equal(codigo, Pos(d, 148, 149));
    }

    private static Remessa400 ComTitulo(Func<Titulo, Titulo> alterar)
    {
        var remessa = Milestone3Fixtures.Remessa400(Bancos.BancoDoBrasil);
        return remessa with { Titulos = [alterar(remessa.Titulos[0])] };
    }

    // Posições do manual (base 1, inclusivas).
    private static string Pos(string linha, int inicio, int fim) => linha.Substring(inicio - 1, fim - inicio + 1);
}
