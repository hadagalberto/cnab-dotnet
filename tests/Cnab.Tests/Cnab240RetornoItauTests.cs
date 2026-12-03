namespace Cnab.Tests;

using Cnab.Arquivo;
using Cnab.Layouts.Cnab240;
using Cnab.Layouts.Cnab240.Registros;
using Cnab.Modelo;
using Xunit;

/// <summary>
/// Plano de melhorias 2026-12, item 4: segmento T/U do retorno de cobrança do
/// Itaú. Fonte: "Cobrança Bancária — Intercâmbio Eletrônico de Arquivos,
/// Layout de Arquivos FEBRABAN 240", Itaú, janeiro/2017, seção 3.2
/// (Arquivo Retorno), páginas 14 (segmento T) e 15 (segmento U). Linhas
/// escritas à mão posição por posição a partir dessas tabelas.
/// </summary>
public class Cnab240RetornoItauTests
{
    [Fact]
    public void SegmentoTU_LayoutItau_LidoNasPosicoesDoManual()
    {
        var header = Milestone3Fixtures.NovaLinha240()
            .Por(1, "341").Por(4, "0000").Por(8, "0")
            .Por(18, "2").Por(19, "00000000000191")
            .Por(53, "00000").Por(59, "000000000000")
            .Por(143, "2").Por(144, "20122026").Por(152, "000000").Por(158, "000000")
            .Por(164, "040")
            .ToString();
        var lote = Milestone3Fixtures.NovaLinha240()
            .Por(1, "341").Por(4, "0001").Por(8, "1")
            .Por(9, "T").Por(10, "01").Por(14, "030")
            .Por(18, "2").Por(19, "00000000000191")
            .Por(54, "00000").Por(60, "000000000000")
            .Por(184, "00000001").Por(192, "20122026").Por(200, "00000000")
            .ToString();

        // Segmento T (p. 14): 16-17 ocorrência, 18 '0', 19-22 agência,
        // 23-30 zeros, 31-35 conta, 36 zero, 37 DAC, 38-40 carteira,
        // 41-48 nosso número, 49 DAC, 50-57 brancos, 58 zero, 59-68 seu
        // número, 69-73 brancos, 74-81 vencimento, 82-96 valor, 97-99 zeros,
        // 100-104 agência cobradora, 105 DAC, 106-130 uso da empresa,
        // 131-132 zeros, 133 tipo de inscrição, 134-148 inscrição,
        // 149-178 nome (30), 179-188 brancos, 189-198 zeros, 199-213
        // tarifas, 214-221 erros, 222-223 código de liquidação.
        var t = Milestone3Fixtures.NovaLinha240()
            .Por(1, "341").Por(4, "0001").Por(8, "3").Por(9, "00001").Por(14, "T")
            .Por(16, "06")
            .Por(18, "0").Por(19, "1234").Por(23, "00000000").Por(31, "56789").Por(36, "0").Por(37, "1")
            .Por(38, "109").Por(41, "12345678").Por(49, "9")
            .Por(58, "0").Por(59, "NF00000001")
            .Por(74, "20122026")
            .Por(82, "000000000150050")
            .Por(97, "000").Por(100, "01234").Por(105, "7")
            .Por(106, "PEDIDO-42")
            .Por(131, "00").Por(133, "1").Por(134, "000012345678909")
            .Por(149, "PAGADOR SINTETICO")
            .Por(189, "0000000000")
            .Por(199, "000000000000250")
            .Por(222, "AA")
            .ToString();

        // Segmento U (p. 15): 18-32 juros/multa, 33-47 desconto, 48-62
        // abatimento, 63-77 IOF, 78-92 e 93-107 valor lançado em conta,
        // 108-137 zeros, 138-145 data de ocorrência, 146-153 data de crédito.
        var u = Milestone3Fixtures.NovaLinha240()
            .Por(1, "341").Por(4, "0001").Por(8, "3").Por(9, "00002").Por(14, "U")
            .Por(16, "06")
            .Por(18, "000000000000125")
            .Por(33, "000000000000075")
            .Por(48, "000000000000000")
            .Por(63, "000000000000010")
            .Por(78, "000000000150050")
            .Por(93, "000000000149840")
            .Por(108, new string('0', 30))
            .Por(138, "20122026").Por(146, "21122026")
            .ToString();
        var trailerLote = RegistroCnab<TrailerLoteCobranca240>.Escrever(new TrailerLoteCobranca240
        {
            Banco = 341,
            Lote = 1,
            TipoRegistro = 5,
            QuantidadeRegistros = 4,
        });
        var trailerArquivo = RegistroCnab<TrailerArquivo240>.Escrever(new TrailerArquivo240
        {
            Banco = 341,
            Lote = 9999,
            TipoRegistro = 9,
            QuantidadeLotes = 1,
            QuantidadeRegistros = 6,
        });
        string[] linhas = [header, lote, t, u, trailerLote, trailerArquivo];

        var retorno = LeitorRetorno240.Ler(EscritorDeArquivo.Montar(linhas), Bancos.Itau);
        var item = Assert.Single(Assert.Single(retorno.Lotes).Itens);

        Assert.NotNull(item.TituloItau);
        Assert.Equal("9", item.TituloItau.DacNossoNumero);
        Assert.Equal("AA", item.TituloItau.CodigoLiquidacao);
        Assert.NotNull(item.Titulo);
        // Lido com o segmento T FEBRABAN (38-57), o nosso número seria
        // "109123456789" e a carteira (58) seria 0.
        Assert.Equal("12345678", item.Titulo.NossoNumero);
        Assert.Equal(109, item.Titulo.Carteira);
        Assert.Equal(1234, item.Titulo.Agencia);
        Assert.Equal(56789, item.Titulo.Conta);
        Assert.Equal("NF00000001", item.Titulo.NumeroDocumento);
        Assert.Equal(new DateOnly(2026, 12, 20), item.Titulo.DataVencimento);
        Assert.Equal(1500.50m, item.Titulo.Valor);
        Assert.Equal(1234, item.Titulo.AgenciaCobradora);
        Assert.Equal("PAGADOR SINTETICO", item.Titulo.NomePagador);
        Assert.Equal(2.50m, item.Titulo.ValorTarifa);
        Assert.Empty(item.Motivos);
        Assert.Equal("06", item.Ocorrencia!.Codigo);

        Assert.NotNull(item.Valores);
        Assert.Equal(1.25m, item.Valores.JurosMultaEncargos);
        Assert.Equal(0.75m, item.Valores.ValorDesconto);
        Assert.Equal(0.10m, item.Valores.ValorIof);
        Assert.Equal(1500.50m, item.Valores.ValorPago);
        Assert.Equal(1498.40m, item.Valores.ValorLiquido);
        Assert.Equal(new DateOnly(2026, 12, 20), item.Valores.DataOcorrencia);
        Assert.Equal(new DateOnly(2026, 12, 21), item.Valores.DataCredito);
        Assert.Equal(linhas, LeitorRetorno240.EscreverLinhas(retorno));
    }
}
