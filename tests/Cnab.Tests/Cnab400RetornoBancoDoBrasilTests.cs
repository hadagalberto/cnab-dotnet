namespace Cnab.Tests;

using System.Text;
using System.Text.Json;
using Cnab.Arquivo;
using Cnab.Cli;
using Cnab.Layouts.Cnab240;
using Cnab.Layouts.Cnab400;

public sealed class Cnab400RetornoBancoDoBrasilTests
{
    // BB, CBR643 Pos7 (novembro/2026), pp. 3–6, 15–16 e notas 05, 07, 10–11.
    // https://www.bb.com.br/docs/pub/emp/empl/dwn/Doc2628CBR643Pos7.pdf
    [Fact]
    public void Retorno_LeCamposNasPosicoesCbr643EPreservaRegistrosAuxiliares()
    {
        var conteudo = Retorno();
        using var leitor = new StringReader(conteudo);
        var retorno = LeitorRetorno400.Ler(conteudo);
        var streaming = LeitorRetorno400.LerItens(leitor).ToArray();
        Assert.Equal(1, retorno.Banco.Codigo);
        Assert.Equal(42, retorno.HeaderArquivo.NumeroSequencialArquivo);
        Assert.Equal(new DateOnly(2026, 12, 6), retorno.HeaderArquivo.DataGeracao);
        Assert.Equal(4, retorno.TrailerArquivo.NumeroSequencialArquivo);
        Assert.Equal(2, streaming.Length);
        Assert.Collection(retorno.Itens, item =>
        {
            Assert.Equal(7, item.TipoRegistro);
            Assert.Equal("12345670000000042", item.NossoNumero);
            Assert.Equal("DOC-42", item.SeuNumero);
            Assert.Equal(FamiliaOcorrencia.Liquidacao, item.Ocorrencia!.Familia);
            var valores = Assert.IsType<ValoresRetorno400>(item.Valores);
            Assert.Equal(1234.56m, valores.ValorTitulo);
            Assert.Equal(1000.01m, valores.ValorPago);
            Assert.Equal(997.01m, valores.ValorLiquido);
            Assert.Equal(3m, valores.Tarifa);
            Assert.Equal(2.5m, valores.JurosMulta);
            Assert.Equal(4.2m, valores.Desconto);
            Assert.Equal(5.3m, valores.Abatimento);
            Assert.Equal(6.4m, valores.Iof);
            Assert.Equal(new DateOnly(2026, 12, 2), valores.DataVencimento);
            Assert.Equal(new DateOnly(2026, 12, 4), valores.DataOcorrencia);
            Assert.Equal(new DateOnly(2026, 12, 5), valores.DataCredito);
        }, registroAuxiliar =>
        {
            Assert.Equal(5, registroAuxiliar.TipoRegistro);
            Assert.Null(registroAuxiliar.Valores);
        });
        Assert.Equal(Encoding.Latin1.GetBytes(conteudo), Encoding.Latin1.GetBytes(
            EscritorDeArquivo.Montar(LeitorRetorno400.EscreverLinhas(retorno))));
    }

    [Theory]
    [InlineData("02", FamiliaOcorrencia.EntradaConfirmada)]
    [InlineData("03", FamiliaOcorrencia.EntradaRejeitada)]
    [InlineData("07", FamiliaOcorrencia.Liquidacao)]
    [InlineData("09", FamiliaOcorrencia.Baixa)]
    [InlineData("19", FamiliaOcorrencia.Informativo)]
    [InlineData("96", FamiliaOcorrencia.Tarifa)]
    public void Retorno_ClassificaComandosDoBb(string comando, FamiliaOcorrencia familia)
    {
        var item = LeitorRetorno400.Ler(Retorno(comando, "09")).Itens[0];
        Assert.Equal(comando, item.Ocorrencia!.Codigo);
        Assert.Equal(familia, item.Ocorrencia.Familia);
        if (comando == "03")
        {
            var motivo = Assert.Single(item.Motivos);
            Assert.Equal("09", motivo.Codigo);
            Assert.Contains("vencimento", motivo.Descricao, StringComparison.OrdinalIgnoreCase);
        }
        else
        {
            Assert.Empty(item.Motivos);
        }
    }

    [Fact]
    public void Retorno_RecusaTipoNaoPublicadoComLocalizacao()
    {
        var linhas = Retorno().Split("\r\n");
        linhas[1] = "8" + linhas[1][1..];
        var erro = Assert.Throws<CampoCnabException>(() => LeitorRetorno400.Ler(string.Join("\r\n", linhas)));
        Assert.Equal(2, erro.Linha);
        Assert.Equal(1, erro.Coluna);
    }

    [Fact]
    public void Cli_ParseValidateInspect_ReconhecemCBR643()
    {
        var diretorio = Directory.CreateTempSubdirectory("cnab-cbr643-");
        try
        {
            var arquivo = Path.Combine(diretorio.FullName, "retorno.ret");
            File.WriteAllText(arquivo, Retorno(), Encoding.Latin1);
            var parse = Cli.Executar(["parse", arquivo, "--json"]);
            Assert.Equal(0, parse.CodigoSaida);
            using var json = JsonDocument.Parse(parse.Texto);
            Assert.Equal(1000.01m, json.RootElement.GetProperty("itens")[0].GetProperty("valores").GetProperty("valorPago").GetDecimal());
            Assert.Equal(0, Cli.Executar(["validate", arquivo]).CodigoSaida);
            var inspect = Cli.Executar(["inspect", arquivo, "--bank", "001"]);
            Assert.Equal(0, inspect.CodigoSaida);
            Assert.Contains("254-266", inspect.Texto, StringComparison.Ordinal);
        }
        finally
        {
            diretorio.Delete(recursive: true);
        }
    }

    private static string Retorno(string comando = "06", string natureza = "01") =>
        Linha((1, "02RETORNO01COBRANCA"), (77, "001BANCODOBRASIL"), (95, "0612260000042"),
            (150, "1234567"), (395, "000001"))
        + Linha((1, "7"), (64, "12345670000000042"), (87, natureza), (109, comando), (111, "041226DOC-42"),
            (147, "0212260000000123456"), (176, "0512260000200"), (189, "0000000000100"),
            (215, "0000000000640"), (228, "0000000000530"), (241, "0000000000420"),
            (254, "0000000100001"), (267, "0000000000250"), (306, "00000000997012"), (395, "000002"))
        + Linha((1, "50100"), (6, "auditoria@example.invalid"), (395, "000003"))
        + Linha((1, "9201001"), (18, "0000000100000000123456"), (395, "000004"));

    private static string Linha(params (int Posicao, string Valor)[] campos)
    {
        var linha = new string(' ', 400).ToCharArray();
        foreach (var (posicao, valor) in campos)
        {
            valor.CopyTo(0, linha, posicao - 1, valor.Length);
        }

        return new string(linha) + "\r\n";
    }
}
