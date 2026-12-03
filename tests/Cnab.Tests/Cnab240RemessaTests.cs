namespace Cnab.Tests;

using System.Globalization;
using Cnab.Layouts.Cnab240;
using Cnab.Modelo;
using Xunit;

/// <summary>Testes de geração de remessa CNAB 240, incluindo golden byte-exato.</summary>
public class Cnab240RemessaTests
{
    [Fact]
    public void Golden_BancoDoBrasil_Cobranca_ByteExato()
    {
        var esperado = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Golden", "bb_cobranca.rem"));
        var atual = GeradorRemessa240.Gerar(Cnab240Fixtures.RemessaCobranca(Bancos.BancoDoBrasil));
        Assert.Equal(esperado, atual);
    }

    [Fact]
    public void Golden_BancoDoBrasil_Cobranca_TemSeisRegistrosDe240()
    {
        var linhas = GeradorRemessa240.GerarLinhas(Cnab240Fixtures.RemessaCobranca(Bancos.BancoDoBrasil));
        Assert.Equal(6, linhas.Count);
        Assert.All(linhas, linha => Assert.Equal(240, linha.Length));
    }

    [Fact]
    public void BancoDoBrasil_UsaVersoesDeLayoutDoManual()
    {
        var linhas = GeradorRemessa240.GerarLinhas(Cnab240Fixtures.RemessaCobranca(Bancos.BancoDoBrasil));
        Assert.Equal("083", linhas[0].Substring(163, 3));
        Assert.Equal("042", linhas[1].Substring(13, 3));
        Assert.Equal("R", linhas[1].Substring(8, 1));
        Assert.Equal("BANCO DO BRASIL S.A.", linhas[0].Substring(102, 20).TrimEnd());
    }

    [Fact]
    public void Caixa_CodigoBeneficiario_OcupaPosicoesDoManual()
    {
        var remessa = Cnab240Fixtures.RemessaCobranca(Bancos.Caixa);
        var titulo = remessa.LotesCobranca[0].Titulos[0] with { NossoNumero = "123412345671" };
        remessa = remessa with
        {
            CodigoBeneficiario = "339578",
            LotesCobranca = [remessa.LotesCobranca[0] with { Titulos = [titulo] }],
        };
        var linhas = GeradorRemessa240.GerarLinhas(remessa);

        // Header de arquivo: 33-52 uso exclusivo CAIXA (zeros), 59-65 código
        // do beneficiário com 7 posições (G007 do manual SIGCB 67.118 v031).
        Assert.Equal(new string('0', 20), linhas[0].Substring(32, 20));
        Assert.Equal("0339578", linhas[0].Substring(58, 7));
        // Header de lote: 34-40 beneficiário, 41-53 zeros.
        Assert.Equal("0339578", linhas[1].Substring(33, 7));
        Assert.Equal(new string('0', 13), linhas[1].Substring(40, 13));
        // Segmento P: 24-30 beneficiário, 31-37 zeros, 43-57 nosso número.
        Assert.Equal("0339578", linhas[2].Substring(23, 7));
        Assert.Equal(new string('0', 7), linhas[2].Substring(30, 7));
        Assert.Equal("000123412345671", linhas[2].Substring(42, 15));
        Assert.Equal(new string('0', 10), linhas[2].Substring(229, 10));
    }

    [Fact]
    public void Santander_UsaLayoutProprioNosHeadersEPeriodoP()
    {
        var remessa = Cnab240Fixtures.RemessaCobranca(Bancos.Santander);
        var titulo = remessa.LotesCobranca[0].Titulos[0] with { NossoNumero = "123412345671" };
        remessa = remessa with
        {
            Convenio = "000000000000001",
            LotesCobranca = [remessa.LotesCobranca[0] with { Titulos = [titulo] }],
        };
        var linhas = GeradorRemessa240.GerarLinhas(remessa);

        Assert.Equal("033", linhas[0].Substring(0, 3));
        Assert.Equal(new string(' ', 8), linhas[0].Substring(8, 8));
        Assert.Equal("000000000000191", linhas[0].Substring(17, 15));
        Assert.Equal("000000000000001", linhas[0].Substring(32, 15));
        Assert.Equal("040", linhas[0].Substring(163, 3));
        Assert.Equal("030", linhas[1].Substring(13, 3));
        Assert.Equal("000000000000191", linhas[1].Substring(18, 15));
        Assert.Equal("000000000000001", linhas[1].Substring(53, 15));
        // Revisão 2026-11-20 (item 7): o nosso número do Santander agora entra
        // com o DV do manual v34 (12 dígitos + DV = 123412345671-4), não cru.
        Assert.Equal("1234123456714", linhas[2].Substring(44, 13));
        Assert.Equal("0", linhas[2].Substring(224, 1));
    }

    [Fact]
    public void Sicoob_UsaVersoesDoGuiaDeImportacao()
    {
        var linhas = GeradorRemessa240.GerarLinhas(Cnab240Fixtures.RemessaCobranca(Bancos.Sicoob));
        Assert.Equal("087", linhas[0].Substring(163, 3));
        Assert.Equal("0", linhas[0].Substring(71, 1));
        Assert.Equal("00000000", linhas[1].Substring(199, 8));
        Assert.Equal("09", linhas[2].Substring(227, 2));
    }

    [Fact]
    public void TrailerDeArquivo_ContaLotesERegistros()
    {
        var remessa = Cnab240Fixtures.RemessaCobranca(Bancos.BancoDoBrasil);
        remessa = remessa with
        {
            LotesPagamento = [Cnab240Fixtures.LoteTed(Cnab240Fixtures.Cedente(Bancos.BancoDoBrasil))],
        };
        var linhas = GeradorRemessa240.GerarLinhas(remessa);
        var trailer = linhas[^1];
        Assert.Equal("000002", trailer.Substring(17, 6));
        Assert.Equal(linhas.Count.ToString("D6", CultureInfo.InvariantCulture), trailer.Substring(23, 6));
        Assert.Equal("9999", trailer.Substring(3, 4));
    }

    [Fact]
    public void TrailerDePagamento_SomaValoresEQuantidadeDeRegistros()
    {
        var cedente = Cnab240Fixtures.Cedente(Bancos.BancoDoBrasil);
        var remessa = new Remessa240
        {
            Banco = Bancos.BancoDoBrasil,
            Cedente = cedente,
            NumeroSequencialArquivo = 1,
            DataGeracao = new DateOnly(2026, 11, 20),
            HoraGeracao = new TimeOnly(10, 15, 30),
            LotesPagamento = [Cnab240Fixtures.LoteTed(cedente)],
        };
        var linhas = GeradorRemessa240.GerarLinhas(remessa);
        var trailer = linhas[^2];
        Assert.Equal("5", trailer.Substring(7, 1));
        Assert.Equal("000000000000025075", trailer.Substring(23, 18));
        // header de lote + A + B + trailer = 4 registros
        Assert.Equal("000004", trailer.Substring(17, 6));
    }

    [Fact]
    public void PagamentoTed_GeraSegmentosAEBComNSRSequencial()
    {
        var cedente = Cnab240Fixtures.Cedente(Bancos.BancoDoBrasil);
        var remessa = new Remessa240
        {
            Banco = Bancos.BancoDoBrasil,
            Cedente = cedente,
            NumeroSequencialArquivo = 1,
            DataGeracao = new DateOnly(2026, 11, 20),
            HoraGeracao = new TimeOnly(10, 15, 30),
            LotesPagamento = [Cnab240Fixtures.LoteTed(cedente)],
        };
        var linhas = GeradorRemessa240.GerarLinhas(remessa);
        Assert.Equal("A", linhas[2].Substring(13, 1));
        Assert.Equal("B", linhas[3].Substring(13, 1));
        Assert.Equal("00001", linhas[2].Substring(8, 5));
        Assert.Equal("00002", linhas[3].Substring(8, 5));
        Assert.Equal("018", linhas[2].Substring(17, 3));
        Assert.Equal("237", linhas[2].Substring(20, 3));
        Assert.Equal("000000000025075", linhas[2].Substring(119, 15));
        Assert.Equal("00000000000191", linhas[3].Substring(18, 14));
    }

    [Fact]
    public void Arquivo_UsaCrLfPorPadraoELatin1()
    {
        var conteudo = GeradorRemessa240.Gerar(Cnab240Fixtures.RemessaCobranca(Bancos.BancoDoBrasil));
        Assert.Contains("\r\n", conteudo, StringComparison.Ordinal);
        Assert.DoesNotContain("\n\n", conteudo, StringComparison.Ordinal);
    }

    // ------------------------------------------------------------------
    // Plano de melhorias 2026-12, item 3. Fonte: "Particularidades BB —
    // Leiaute CNAB 240", novembro/2026 (bb.com.br/docs/pub/emp/empl/dwn/
    // CNAB240SegPQRSTY.pdf). Campo 07.0 (header de arquivo 33-52) e 11.1
    // (header de lote 34-53): "Preencher com 9999999990014CCVVV , onde
    // 999999999 = convênio alinhado à direita com zeros à esquerda; 0014 para
    // cobrança cedente; CC = carteira; VVV = variação; e preencher as duas
    // últimas posições com brancos". Convênio 1234567, carteira 17, variação
    // 019 → "001234567" + "0014" + "17" + "019" + "  ".
    // ------------------------------------------------------------------
    [Fact]
    public void BancoDoBrasil_HeaderConvenioNoFormatoBb()
    {
        var linhas = GeradorRemessa240.GerarLinhas(RemessaBbConvenio7());
        Assert.Equal("001234567001417019  ", linhas[0].Substring(32, 20));
        Assert.Equal("001234567001417019  ", linhas[1].Substring(33, 20));
    }

    [Fact]
    public void BancoDoBrasil_RemessaDeTeste_GravaTsNoHeaderDeLote()
    {
        // 11.1 BB5 (header de lote 52-53): "TS" identifica remessa de testes.
        // O header de arquivo (07.0) não tem campo de teste: 51-52 = brancos.
        var linhas = GeradorRemessa240.GerarLinhas(RemessaBbConvenio7() with { RemessaTesteBb = true });
        Assert.Equal("001234567001417019  ", linhas[0].Substring(32, 20));
        Assert.Equal("001234567001417019TS", linhas[1].Substring(33, 20));
    }

    [Theory]
    [InlineData("", "019", "CarteiraBb")]
    [InlineData("17", "", "VariacaoCarteiraBb")]
    [InlineData("1", "019", "CarteiraBb")]
    [InlineData("17", "19", "VariacaoCarteiraBb")]
    public void BancoDoBrasil_SemCarteiraOuVariacao_Rejeitado(string carteira, string variacao, string campo)
    {
        var remessa = RemessaBbConvenio7() with { CarteiraBb = carteira, VariacaoCarteiraBb = variacao };
        var erro = Assert.Throws<ArgumentException>(() => GeradorRemessa240.GerarLinhas(remessa));
        Assert.Equal(campo, erro.ParamName);
        Assert.Contains(campo, erro.Message, StringComparison.Ordinal);
    }

    // Campo 14.3P (posição 58), Particularidades BB: "1 – para carteira
    // 11/12 na modalidade Simples; 2 ou 3 – para carteira 11/17 modalidade
    // Vinculada/Caucionada e carteira 31; 4 – para carteira 11/17 modalidade
    // Descontada e carteira 51; 7 – para carteira 17 modalidade Simples".
    [Theory]
    [InlineData("11", CarteiraCobranca240.Simples, '1')]
    [InlineData("12", CarteiraCobranca240.Simples, '1')]
    [InlineData("17", CarteiraCobranca240.Simples, '7')]
    [InlineData("17", CarteiraCobranca240.Vinculada, '2')]
    [InlineData("11", CarteiraCobranca240.Caucionada, '3')]
    [InlineData("17", CarteiraCobranca240.Descontada, '4')]
    [InlineData("31", CarteiraCobranca240.Simples, '2')]
    [InlineData("51", CarteiraCobranca240.Simples, '4')]
    public void BancoDoBrasil_SegmentoP_CodigoDaCarteiraDoManual(string carteira, CarteiraCobranca240 modalidade, char esperado)
    {
        var remessa = ComCarteira(RemessaBbConvenio7(), carteira) with
        {
            Opcoes = new OpcoesGeracao240 { ClassificarCarteira = _ => modalidade },
        };
        var p = GeradorRemessa240.GerarLinhas(remessa)[2];
        Assert.Equal('P', p[13]);
        Assert.Equal(esperado, p[57]);
    }

    [Theory]
    [InlineData("109")]
    [InlineData("18")]
    public void SegmentoP_CarteiraDesconhecida_Rejeitada(string carteira)
    {
        // Antes, "109" virava 9 (último dígito) sem aviso.
        var remessa = ComCarteira(RemessaBbConvenio7(), carteira);
        var erro = Assert.Throws<ArgumentException>(() => GeradorRemessa240.GerarLinhas(remessa));
        Assert.Contains(carteira, erro.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(104, '1')]
    [InlineData(237, '1')]
    [InlineData(748, '1')]
    [InlineData(756, '1')]
    [InlineData(33, '1')]
    public void SegmentoP_CarteiraSimples_UsaC006(int banco, char esperado)
    {
        // FEBRABAN V10.9, C006: '1' = cobrança simples (o título usa a
        // carteira "109"/"19", cujo último dígito era gravado antes). Santander
        // H7815 v6, nota 5: '1' = cobrança simples.
        var linhas = GeradorRemessa240.GerarLinhas(Milestone3Fixtures.Remessa240(Bancos.Obter(banco)));
        var p = linhas.Single(l => l[7] == '3' && l[13] == 'P');
        Assert.Equal(esperado, p[57]);
    }

    [Fact]
    public void Santander_ModalidadeVinculada_SemCodigoPublicado_Rejeitada()
    {
        var remessa = Milestone3Fixtures.Remessa240(Bancos.Santander) with
        {
            Opcoes = new OpcoesGeracao240 { ClassificarCarteira = _ => CarteiraCobranca240.Vinculada },
        };
        Assert.Throws<ArgumentException>(() => GeradorRemessa240.GerarLinhas(remessa));
    }

    [Theory]
    [InlineData("001_cobranca_240.rem")]
    [InlineData("bb_cobranca.rem")]
    public void GoldenBb_ConvenioECarteiraLiteraisDoManual(string arquivo)
    {
        // Bytes editados à mão a partir do manual (convênio 1234, carteira 17,
        // variação 019; P58 = 7), não regenerados pelo gerador.
        var linhas = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Golden", arquivo)).Split("\r\n");
        Assert.Equal("000001234001417019  ", linhas[0].Substring(32, 20));
        Assert.Equal("000001234001417019  ", linhas[1].Substring(33, 20));
        Assert.Equal('7', linhas.Single(l => l.Length == 240 && l[13] == 'P')[57]);
    }

    [Fact]
    public void GoldenBb_TituloSemJuros_CodigoIsento()
    {
        // bb_cobranca.rem não tem juros. FEBRABAN 240 V10.9, 27.3P/C018, e
        // Particularidades BB 27.3P: '1' valor por dia, '2' taxa mensal,
        // '3' isento. O byte 118 do P foi editado à mão de '0' (fora do
        // domínio) para '3'; data 119-126 e valor 127-141 seguem zerados.
        var linhas = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Golden", "bb_cobranca.rem")).Split("\r\n");
        var p = linhas.Single(l => l.Length == 240 && l[13] == 'P');
        Assert.Equal("3" + new string('0', 23), p.Substring(117, 24));
    }

    private static Remessa240 RemessaBbConvenio7()
    {
        // Convênio de 7 posições: nosso número = convênio (7) + sequencial (10),
        // sem DV (Particularidades BB, 13.3P, item c).
        var remessa = Cnab240Fixtures.RemessaCobranca(Bancos.BancoDoBrasil, convenio: "1234567");
        return ComNossoNumero(remessa, "0000000002");
    }

    private static Remessa240 ComNossoNumero(Remessa240 remessa, string nossoNumero) =>
        remessa with
        {
            LotesCobranca =
            [
                remessa.LotesCobranca[0] with
                {
                    Titulos = [remessa.LotesCobranca[0].Titulos[0] with { NossoNumero = nossoNumero }],
                },
            ],
        };

    private static Remessa240 ComCarteira(Remessa240 remessa, string carteira) =>
        remessa with
        {
            LotesCobranca =
            [
                remessa.LotesCobranca[0] with
                {
                    Titulos = [remessa.LotesCobranca[0].Titulos[0] with { Carteira = carteira }],
                },
            ],
        };

    // Plano de melhorias 2026-12, item 10. FEBRABAN V10.9, G038: o sequencial
    // do registro no lote (posições 9-13) tem 5 dígitos, logo um lote comporta
    // no máximo 99999 segmentos de detalhe. 50000 títulos sem multa geram
    // P + Q = 100000 detalhes. Antes, a geração falhava no meio da escrita com
    // "Valor com 6 dígito(s) não cabe no campo de 5 posição(ões)".
    [Fact]
    public void LoteAcimaDoLimite_MensagemClara()
    {
        var remessa = Cnab240Fixtures.RemessaCobranca(Bancos.BancoDoBrasil);
        var titulo = remessa.LotesCobranca[0].Titulos[0];
        remessa = remessa with
        {
            LotesCobranca = [remessa.LotesCobranca[0] with { Titulos = Enumerable.Repeat(titulo, 50_000).ToList() }],
        };

        var erro = Assert.Throws<ArgumentException>(() => GeradorRemessa240.GerarLinhas(remessa));
        Assert.Contains("99999", erro.Message, StringComparison.Ordinal);
        Assert.Contains("100000", erro.Message, StringComparison.Ordinal);
        Assert.Contains("lotes", erro.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void LoteNoLimite_GeraSequencial99998()
    {
        // 49999 títulos × (P + Q) = 99998 detalhes: cabe no lote.
        var remessa = Cnab240Fixtures.RemessaCobranca(Bancos.BancoDoBrasil);
        var titulo = remessa.LotesCobranca[0].Titulos[0];
        remessa = remessa with
        {
            LotesCobranca = [remessa.LotesCobranca[0] with { Titulos = Enumerable.Repeat(titulo, 49_999).ToList() }],
        };

        var linhas = GeradorRemessa240.GerarLinhas(remessa);
        Assert.Equal("99998", linhas[^3].Substring(8, 5));
        Assert.Equal("100000", linhas[^2].Substring(17, 6)); // G057: 99998 + header + trailer
    }

    // Plano de melhorias 2026-12, item 5 (divergência apontada pela
    // verificação cruzada com a BoletoNetCore). Espécie do título, segmento P
    // 107-108. FEBRABAN V10.9 C015: '03' = DMI, '01' = CH (cheque). Itaú
    // (jan/2017, nota 11): '01' = duplicata mercantil. Santander (H7815 v6,
    // nota 20): '02' = DM; não há código "por indicação".
    [Theory]
    [InlineData(1, "03")]
    [InlineData(104, "03")]
    [InlineData(237, "03")]
    [InlineData(748, "03")]
    [InlineData(756, "03")]
    [InlineData(341, "01")]
    [InlineData(33, "02")]
    public void SegmentoP_EspecieDuplicataMercantil_TabelaDoManual(int banco, string esperado)
    {
        var linhas = GeradorRemessa240.GerarLinhas(Milestone3Fixtures.Remessa240(Bancos.Obter(banco)));
        var p = linhas.Single(l => l[7] == '3' && l[13] == 'P');
        Assert.Equal(esperado, p.Substring(106, 2));
    }

    [Fact]
    public void SegmentoP_EspecieSemCodigoNoBanco_Rejeitada()
    {
        // H7815 nota 20 não tem código para "outros"; gravar um número
        // qualquer seria pior do que recusar.
        var remessa = Milestone3Fixtures.Remessa240(Bancos.Santander);
        var titulo = remessa.LotesCobranca[0].Titulos[0] with { Especie = EspecieDocumento.Outros };
        remessa = remessa with { LotesCobranca = [remessa.LotesCobranca[0] with { Titulos = [titulo] }] };
        var erro = Assert.Throws<ArgumentException>(() => GeradorRemessa240.GerarLinhas(remessa));
        Assert.Contains("MapaEspecies", erro.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void SegmentoP_MapaDeEspeciesDoChamador_TemPrioridade()
    {
        var remessa = Milestone3Fixtures.Remessa240(Bancos.Bradesco) with
        {
            Opcoes = new OpcoesGeracao240
            {
                MapaEspecies = new Dictionary<EspecieDocumento, int> { [EspecieDocumento.DuplicataMercantilIndicacao] = 2 },
            },
        };
        var p = GeradorRemessa240.GerarLinhas(remessa).Single(l => l[7] == '3' && l[13] == 'P');
        Assert.Equal("02", p.Substring(106, 2));
    }

    [Fact]
    public void Itau_SegmentoP_ComplementosDoManual()
    {
        // Itaú, "Layout de Arquivos FEBRABAN 240" (jan/2017), segmento P de
        // remessa: 118 = zero (complemento), 119-126 data de juros, 225-226
        // prazo de baixa 9(02), 227-239 zeros 9(13).
        var p = GeradorRemessa240.GerarLinhas(Milestone3Fixtures.Remessa240(Bancos.Itau))
            .Single(l => l[7] == '3' && l[13] == 'P');
        Assert.Equal('0', p[117]);
        Assert.Equal("21122026", p.Substring(118, 8));
        Assert.Equal("00", p.Substring(224, 2));
        Assert.Equal(new string('0', 13), p.Substring(226, 13));
    }
}
