namespace Cnab.Tests;

using Cnab.Arquivo;
using Cnab.Cli;
using Cnab.Layouts.Cnab240;

public sealed class Cnab240RetornoCaixaTests
{
    [Fact]
    public void RetornoCaixa_SegmentosTUUsamPosicoesSigcb()
    {
        // CAIXA 67.118 v031, §§3.6.3–3.6.4 (pp. 40–42): carteira em 58,
        // vencimento em 74–81, valor em 82–96, tarifa em 199–213.
        // https://www.caixa.gov.br/Downloads/cobranca-caixa/Manual_de_Leiaute_de_Arquivo_Eletronico_CNAB_240.pdf#page=40
        var linhas = LinhasCnab.Separar(RetornoFixtures.Cnab240(104, 1, 1234.56m)).ToArray();
        linhas[2] = Milestone3Fixtures.NovaLinha240()
            .Por(1, "1040001300001T 06")
            .Por(18, "0000001200015000000")
            .Por(39, "01400000000000001971")
            .Por(59, "DOC-CAIXA")
            .Por(74, "25122026000000000123456")
            .Por(97, "104001234")
            .Por(106, "CONTROLE-42")
            .Por(131, "091000011144477735")
            .Por(149, "PAGADOR SINTETICO")
            .Por(199, "000000000000311")
            .ToString();
        linhas[3] = Milestone3Fixtures.NovaLinha240()
            .Por(1, "1040001300002U 06")
            .Por(18, "000000000000100")
            .Por(33, "000000000000020")
            .Por(48, "000000000000030")
            .Por(63, "000000000000040")
            .Por(78, "000000000123456")
            .Por(93, "000000000123145")
            .Por(138, "2512202626122026")
            .ToString();
        var conteudo = string.Join("\r\n", linhas) + "\r\n";
        var retorno = LeitorRetorno240.Ler(conteudo);
        var item = Assert.Single(Assert.Single(retorno.Lotes).Itens);
        var titulo = Assert.IsType<Cnab.Layouts.Cnab240.Registros.SegmentoT240>(item.Titulo);
        Assert.Equal("14000000000000019", titulo.NossoNumero);
        Assert.Equal("DOC-CAIXA", titulo.NumeroDocumento);
        Assert.Equal(1, titulo.Carteira);
        Assert.Equal(new DateOnly(2026, 12, 25), titulo.DataVencimento);
        Assert.Equal(1234.56m, titulo.Valor);
        Assert.Equal(3.11m, titulo.ValorTarifa);
        Assert.Equal("PAGADOR SINTETICO", titulo.NomePagador);
        var valores = Assert.IsType<Cnab.Layouts.Cnab240.Registros.SegmentoU240>(item.Valores);
        Assert.Equal(1234.56m, valores.ValorPago);
        Assert.Equal(0.40m, valores.ValorIof);
        Assert.Equal(new DateOnly(2026, 12, 26), valores.DataCredito);
        Assert.Equal(linhas, LeitorRetorno240.EscreverLinhas(retorno));

        var diretorio = Directory.CreateTempSubdirectory("cnab-caixa-retorno-");
        try
        {
            var arquivo = Path.Combine(diretorio.FullName, "retorno.ret");
            File.WriteAllText(arquivo, conteudo, CnabEncoding.Latin1);
            var resultado = Cli.Executar(["inspect", arquivo, "--bank", "104"]);
            Assert.Equal(0, resultado.CodigoSaida);
            Assert.Contains("082-096", resultado.Texto, StringComparison.Ordinal);
        }
        finally
        {
            diretorio.Delete(recursive: true);
        }
    }
}
