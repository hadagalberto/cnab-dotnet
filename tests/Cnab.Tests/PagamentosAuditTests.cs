namespace Cnab.Tests;

using Cnab.Layouts.Cnab240;
using Cnab.Modelo;

public sealed class PagamentosAuditTests
{
    // Payloads sintéticos do Manual de Padrões para Iniciação do Pix, §2 (BR Code).
    // https://www.bcb.gov.br/content/estabilidadefinanceira/pix/Regulamento_Pix/II_ManualdePadroesparaIniciacaodoPix.pdf
    // CRC-16/CCITT-FALSE conferido independentemente com Python binascii.crc_hqx, inicial 0xffff.
    private const string QrEstatico = "00020126410014br.gov.bcb.pix0119pix@exemplo.invalid5204000053039865406250.755802BR5905TESTE6006RECIFE62110507AUDIT426304E92E";
    private const string QrDinamico = "00020101021226470014br.gov.bcb.pix2525pix.exemplo.invalid/QR/Aa5204000053039865802BR5905TESTE6006RECIFE62070503***6304FE5C";
    private const string LinhaItau = "34191.10121 34567.880058 71234.570001 6 16670000012345";

    [Theory]
    [InlineData("PIX+a@Exemplo.INVALID", "02 ", "pix+a@exemplo.invalid")]
    [InlineData("+5511000000000", "01 ", "+5511000000000")]
    [InlineData("aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee", "04 ", "aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee")]
    public void PixChave_GravaFormaEChaveSemNormalizarCharset(string chave, string forma, string endereco)
    {
        // FEBRABAN V10.11 G029/G100/G101 e Santander V11.7 G002/G032/G035.
        var linhas = Gerar(TipoPagamento.PixChave, chave: ChavePix.Criar(chave));
        Assert.Equal("45", linhas[1].Substring(11, 2));
        Assert.Equal('A', linhas[2][13]);
        Assert.Equal('B', linhas[3][13]);
        Assert.Equal(forma, linhas[3].Substring(14, 3));
        Assert.Equal(endereco.PadRight(99), linhas[3].Substring(127, 99));
    }

    [Fact]
    public void PixChave_RecusaDocumentoDiferenteDoFavorecido()
    {
        // Santander V11.7 G035: para forma 03, a chave tem de coincidir com a inscrição em 19–32.
        var erro = Assert.Throws<ArgumentException>(() => Gerar(TipoPagamento.PixChave, chave: ChavePix.Criar(DocumentoFiscal.CpfExemplo)));
        Assert.Contains("favorecido", erro.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(QrEstatico, "pix@exemplo.invalid")]
    [InlineData(QrDinamico, "pix.exemplo.invalid/QR/Aa")]
    public void PixQr_SantanderEmiteJ52ComChaveOuUrl(string brcode, string endereco)
    {
        // Santander V11.7, G002, G036/G038/G041: forma 47, J em branco em 18–61,
        // URL/chave em 132–210 do J-52, com 211–240 reservados.
        var linhas = Gerar(TipoPagamento.PixQrCode, brcode);
        Assert.Equal("47030", linhas[1].Substring(11, 5));
        Assert.Equal('J', linhas[2][13]);
        Assert.Equal(new string(' ', 44), linhas[2].Substring(17, 44));
        Assert.Equal("000000000025075", linhas[2].Substring(152, 15));
        Assert.Equal("00002J 0052", linhas[3].Substring(8, 11));
        Assert.Equal(endereco.PadRight(79), linhas[3].Substring(131, 79));
        Assert.Equal(new string(' ', 30), linhas[3][210..]);
        Assert.Equal("000004000000000000025075", linhas[4].Substring(17, 24));
    }

    [Theory]
    [InlineData("sem código")]
    [InlineData(QrEstatico + "0")]
    [InlineData("00020126410014br.gov.bcb.pix0119pix@exemplo.invalid5204000053039865406250.755802BR5905TESTE6006RECIFE62110507AUDIT426304E92F")]
    public void PixQr_RecusaPayloadSemFormatoOuComCrcInvalido(string brcode)
    {
        Assert.Throws<ArgumentException>(() => Gerar(TipoPagamento.PixQrCode, brcode));
    }

    [Fact]
    public void PixQr_RecusaValorDivergenteDoQrEstatico()
    {
        // Santander V11.7 G039: o valor enviado deve coincidir com o QR estático
        // de valor fixo. O campo BR Code 54 06 250.75 contém o valor da linha.
        var erro = Assert.Throws<ArgumentException>(() => Gerar(TipoPagamento.PixQrCode, QrEstatico, valor: 250.76m));
        Assert.Contains("valor", erro.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Boleto_LinhaFormatadaGravaCodigoEDataDoManual()
    {
        // Itaú CNAB 400, anexos 2 e 3 (valor 123,45), e Banpará Anexo 02 (fator 1667 em 21/12/2026).
        var linhas = Gerar(TipoPagamento.BoletoCodigoBarras, LinhaItau);
        Assert.Equal("34196166700000123451101234567880057123457000", linhas[2].Substring(17, 44));
        Assert.Equal("21122026", linhas[2].Substring(91, 8));
    }

    [Fact]
    public void Boleto_UsaDataDoPagamentoParaDistinguirCicloHistorico()
    {
        // Itaú, Anexo 2: no ciclo original 1667 era 01/05/2002. A data de
        // pagamento do arquivo indica o ciclo independentemente do relógio local.
        var linhas = Gerar(TipoPagamento.BoletoCodigoBarras, "34196166700000123451101234567880057123457000",
            data: new DateOnly(2002, 5, 1));
        Assert.Equal("01052002", linhas[2].Substring(91, 8));
    }

    [Theory]
    [InlineData("34191.10122 34567.880058 71234.570001 6 16670000012345")]
    [InlineData("34195166700000123451101234567880057123457000")]
    [InlineData("34191.10121 X34567.880058 71234.570001 6 16670000012345")]
    public void Boleto_RecusaDigitoIncorretoOuCaractereNaoPrevisto(string codigo)
    {
        // Itaú CNAB 400, anexos 2 e 3. DV do campo 1 = 1, DV geral = 6.
        Assert.Throws<ArgumentException>(() => Gerar(TipoPagamento.BoletoCodigoBarras, codigo));
    }

    private static IReadOnlyList<string> Gerar(
        TipoPagamento tipo, string? codigo = null, ChavePix? chave = null, decimal? valor = null, DateOnly? data = null)
    {
        var remessa = Cnab240Fixtures.RemessaCobranca(Bancos.Santander, "1234567890");
        var lote = Cnab240Fixtures.LoteTed(remessa.Cedente);
        var pagamento = lote.Pagamentos[0] with
        {
            Tipo = tipo,
            CodigoDeBarras = codigo,
            Chave = chave,
            Valor = valor ?? lote.Pagamentos[0].Valor,
            Data = data ?? lote.Pagamentos[0].Data,
        };
        return GeradorRemessa240.GerarLinhas(remessa with
        {
            LotesCobranca = [],
            LotesPagamento = [lote with { Pagamentos = [pagamento] }],
        });
    }
}
