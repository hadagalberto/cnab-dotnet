namespace Cnab.Tests;

using Cnab.Arquivo;
using Cnab.Layouts.Cnab240;
using Cnab.Layouts.Cnab240.Registros;
using Cnab.Modelo;
using Xunit;

/// <summary>
/// Plano de melhorias 2026-12, item 4: retorno de cobrança CNAB 240 no layout
/// próprio do Santander. Fonte: "Layout Cobrança H7815 — CNAB 240 Posições,
/// Versão 6 – Fevereiro/2023", página 15 (header de arquivo e de lote de
/// retorno), página 16 (segmento T), página 17 (segmento U) e página 20
/// (trailers). As linhas abaixo foram escritas à mão, posição por posição, a
/// partir dessas tabelas; nada aqui vem do escritor da biblioteca.
/// </summary>
public class Cnab240RetornoSantanderTests
{
    private static IReadOnlyList<string> RetornoH7815(string motivos)
    {
        // Header de arquivo retorno (p. 15): 9-16 brancos, 17 tipo de
        // inscrição, 18-32 inscrição, 33-36 agência, 37 DV, 38-46 conta,
        // 47 DV, 53-61 código do beneficiário, 73-102 empresa, 103-132 banco,
        // 143 código retorno (2), 144-151 data, 158-163 NSA, 164-166 versão.
        var header = Milestone3Fixtures.NovaLinha240()
            .Por(1, "033").Por(4, "0000").Por(8, "0")
            .Por(17, "2").Por(18, "000000000000191")
            .Por(33, "1234").Por(37, "5")
            .Por(38, "001234567").Por(47, "8")
            .Por(53, "987654321")
            .Por(73, "EMPRESA TESTE LTDA")
            .Por(103, "BANCO SANTANDER")
            .Por(143, "2").Por(144, "20122026")
            .Por(158, "000007").Por(164, "040")
            .ToString();

        // Header de lote retorno (p. 15): 9 'T', 10-11 '01', 14-16 versão,
        // 18 tipo de inscrição, 19-33 inscrição, 34-42 código do
        // beneficiário, 54-57 agência, 58 DV, 59-67 conta, 68 DV,
        // 74-103 empresa, 184-191 número do retorno, 192-199 data.
        var lote = Milestone3Fixtures.NovaLinha240()
            .Por(1, "033").Por(4, "0001").Por(8, "1")
            .Por(9, "T").Por(10, "01").Por(14, "030")
            .Por(18, "2").Por(19, "000000000000191")
            .Por(34, "987654321")
            .Por(54, "1234").Por(58, "5")
            .Por(59, "001234567").Por(68, "8")
            .Por(74, "EMPRESA TESTE LTDA")
            .Por(184, "00000007").Por(192, "20122026")
            .ToString();

        // Segmento T retorno (p. 16): 16-17 movimento, 18-21 agência,
        // 22 DV, 23-31 conta, 32 DV, 41-53 nosso número (13), 54 carteira,
        // 55-69 seu número, 70-77 vencimento, 78-92 valor, 93-95 banco
        // cobrador, 96-99 agência cobradora, 100 DV, 101-125 uso da
        // empresa, 126-127 moeda, 128 tipo inscrição pagador, 129-143
        // inscrição, 144-183 nome, 184-193 conta cobrança, 194-208 tarifa,
        // 209-218 motivos (5 × 2).
        // No FEBRABAN V10.9 o nosso número fica em 38-57 e o vencimento em
        // 74-81: lido com o segmento T FEBRABAN, este registro daria
        // valores errados.
        var t = Milestone3Fixtures.NovaLinha240()
            .Por(1, "033").Por(4, "0001").Por(8, "3").Por(9, "00001").Por(14, "T")
            .Por(16, "06")
            .Por(18, "1234").Por(22, "5").Por(23, "001234567").Por(32, "8")
            .Por(41, "0000000000027")
            .Por(54, "1")
            .Por(55, "NF000001")
            .Por(70, "20122026")
            .Por(78, "000000000150050")
            .Por(93, "033").Por(96, "1234").Por(100, "5")
            .Por(101, "PEDIDO-42")
            .Por(126, "09")
            .Por(128, "1").Por(129, "000012345678909")
            .Por(144, "PAGADOR SINTETICO")
            .Por(194, "000000000000250")
            .Por(209, motivos)
            .ToString();

        // Segmento U retorno (p. 17): mesmas posições do FEBRABAN V10.9.
        var u = Milestone3Fixtures.NovaLinha240()
            .Por(1, "033").Por(4, "0001").Por(8, "3").Por(9, "00002").Por(14, "U")
            .Por(16, "06")
            .Por(18, "000000000000125")
            .Por(33, "000000000000075")
            .Por(63, "000000000000010")
            .Por(78, "000000000150050")
            .Por(93, "000000000149840")
            .Por(138, "20122026").Por(146, "21122026")
            .ToString();

        // Trailers (p. 20): 18-23 quantidade de registros do lote; 18-23
        // quantidade de lotes e 24-29 quantidade de registros do arquivo.
        var trailerLote = Milestone3Fixtures.NovaLinha240()
            .Por(1, "033").Por(4, "0001").Por(8, "5").Por(18, "000004")
            .ToString();
        var trailerArquivo = Milestone3Fixtures.NovaLinha240()
            .Por(1, "033").Por(4, "9999").Por(8, "9").Por(18, "000001").Por(24, "000006")
            .ToString();
        return [header, lote, t, u, trailerLote, trailerArquivo];
    }

    [Fact]
    public void SegmentoT_LayoutSantander_LidoNasPosicoesDoManual()
    {
        var linhas = RetornoH7815("A4        ");
        var retorno = LeitorRetorno240.Ler(EscritorDeArquivo.Montar(linhas), Bancos.Santander);

        Assert.True(retorno.LayoutSantanderH7815);
        Assert.Equal(2, retorno.HeaderArquivo.TipoInscricaoEmpresa);
        Assert.Equal("987654321", retorno.HeaderArquivo.Convenio.Trim());
        Assert.Equal(1234, retorno.HeaderArquivo.Agencia);
        Assert.Equal(new DateOnly(2026, 12, 20), retorno.HeaderArquivo.DataGeracao);
        Assert.Equal(7, retorno.HeaderArquivo.NumeroSequencialArquivo);

        var loteLido = Assert.Single(retorno.Lotes);
        Assert.NotNull(loteLido.HeaderCobranca);
        Assert.Equal("987654321", loteLido.HeaderCobranca.Convenio.Trim());
        Assert.Equal(7, loteLido.HeaderCobranca.NumeroRemessaRetorno);
        Assert.Equal(new DateOnly(2026, 12, 20), loteLido.HeaderCobranca.DataGravacao);

        var item = Assert.Single(loteLido.Itens);
        Assert.NotNull(item.TituloSantander);
        Assert.NotNull(item.Titulo);
        Assert.Equal("0000000000027", item.Titulo.NossoNumero.Trim());
        Assert.Equal(1, item.Titulo.Carteira);
        Assert.Equal("NF000001", item.Titulo.NumeroDocumento.Trim());
        Assert.Equal(new DateOnly(2026, 12, 20), item.Titulo.DataVencimento);
        Assert.Equal(1500.50m, item.Titulo.Valor);
        Assert.Equal(33, item.Titulo.BancoCobrador);
        Assert.Equal("PEDIDO-42", item.Titulo.IdentificacaoTituloEmpresa.Trim());
        Assert.Equal("PAGADOR SINTETICO", item.Titulo.NomePagador.Trim());
        Assert.Equal(2.50m, item.Titulo.ValorTarifa);
        Assert.Equal("06", item.Ocorrencia!.Codigo);

        // Segmento U continua FEBRABAN (p. 17).
        Assert.NotNull(item.Valores);
        Assert.Equal(1500.50m, item.Valores.ValorPago);
        Assert.Equal(1498.40m, item.Valores.ValorLiquido);
        Assert.Equal(new DateOnly(2026, 12, 21), item.Valores.DataCredito);

        // Linhas lidas são preservadas byte a byte.
        Assert.Equal(linhas, LeitorRetorno240.EscreverLinhas(retorno));
    }

    [Fact]
    public void SegmentoT_LayoutSantander_MotivosDaPosicao209()
    {
        var retorno = LeitorRetorno240.Ler(EscritorDeArquivo.Montar(RetornoH7815("A4        ")), Bancos.Santander);
        var item = Assert.Single(Assert.Single(retorno.Lotes).Itens);
        // Campo alfanumérico: brancos à direita são removidos na leitura.
        Assert.Equal("A4", item.TituloSantander!.MotivoOcorrencia);
        Assert.Equal("A4", item.Titulo!.MotivoOcorrencia);
        Assert.Equal("A4", Assert.Single(item.Motivos).Codigo);
    }

    [Fact]
    public void RetornoSantanderNoLayoutFebraban_ContinuaLidoComSegmentoTFebraban()
    {
        // H7817 (FEBRABAN puro): header com 9-17 brancos e tipo de inscrição
        // na posição 18. Deve seguir pelo caminho FEBRABAN.
        var linhas = Retorno240Febraban.Linhas(33);
        var retorno = LeitorRetorno240.Ler(EscritorDeArquivo.Montar(linhas), Bancos.Santander);

        Assert.False(retorno.LayoutSantanderH7815);
        var item = Assert.Single(Assert.Single(retorno.Lotes).Itens);
        Assert.Null(item.TituloSantander);
        Assert.Equal(2.50m, item.Titulo!.ValorTarifa);
    }

    private static class Retorno240Febraban
    {
        internal static IReadOnlyList<string> Linhas(int banco)
        {
            var header = Milestone3Fixtures.NovaLinha240()
                .Por(1, $"{banco:000}").Por(4, "0000").Por(8, "0")
                .Por(18, "2").Por(19, "00000000000191")
                .Por(53, "00000").Por(59, "000000000000")
                .Por(152, "000000").Por(158, "000000")
                .Por(143, "2").Por(144, "20092026").Por(164, "103")
                .ToString();
            var lote = Milestone3Fixtures.NovaLinha240()
                .Por(1, $"{banco:000}").Por(4, "0001").Por(8, "1")
                .Por(9, "T").Por(10, "01").Por(14, "060")
                .Por(18, "2").Por(19, "00000000000191")
                .Por(54, "00000").Por(60, "000000000000")
                .Por(184, "00000001").Por(192, "20092026").Por(200, "00000000")
                .ToString();
            // FEBRABAN V10.9, segmento T: tarifa em 199-213.
            var t = Milestone3Fixtures.NovaLinha240()
                .Por(1, $"{banco:000}").Por(4, "0001").Por(8, "3").Por(9, "00001").Por(14, "T")
                .Por(16, "06").Por(199, "000000000000250")
                .ToString();
            var trailerLote = RegistroCnab<TrailerLoteCobranca240>.Escrever(new TrailerLoteCobranca240
            {
                Banco = banco,
                Lote = 1,
                TipoRegistro = 5,
            });
            var trailerArquivo = RegistroCnab<TrailerArquivo240>.Escrever(new TrailerArquivo240
            {
                Banco = banco,
                Lote = 9999,
                TipoRegistro = 9,
                QuantidadeLotes = 1,
                QuantidadeRegistros = 5,
            });
            return [header, lote, t, trailerLote, trailerArquivo];
        }
    }
}
