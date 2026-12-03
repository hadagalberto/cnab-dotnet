namespace Cnab.Tests;

using System.Text;
using Cnab.Arquivo;
using Cnab.Layouts.Cnab240;
using Cnab.Layouts.Cnab400;
using Cnab.Modelo;
using Xunit;

/// <summary>
/// Plano de melhorias 2026-12, item 9: API de streaming. O oráculo de cada
/// teste é a API de string já existente (<c>Ler(string)</c>,
/// <c>Gerar(remessa)</c>), cujo comportamento é coberto pelos testes de
/// manual e de round-trip; aqui se verifica que a variante com
/// <see cref="TextReader"/>/<see cref="TextWriter"/> produz o mesmo resultado.
/// </summary>
public class StreamingTests
{
    [Theory]
    [InlineData("341_cobranca_400.ret")]
    [InlineData("237_cobranca_400.ret")]
    [InlineData("748_cobranca_400.ret")]
    [InlineData("077_cobranca_400.ret")]
    public void Retorno400_TextReaderELerItens_IguaisAoLerString(string arquivo)
    {
        var conteudo = Golden(arquivo);
        var esperado = LeitorRetorno400.Ler(conteudo);

        using var leitor = new StringReader(conteudo);
        var lido = LeitorRetorno400.Ler(leitor);
        using var leitorItens = new StringReader(conteudo);
        var itens = LeitorRetorno400.LerItens(leitorItens).ToList();

        Assert.Equal(LeitorRetorno400.EscreverLinhas(esperado), LeitorRetorno400.EscreverLinhas(lido));
        Assert.Equal(esperado.Itens, lido.Itens, ComparadorItem400.Instancia);
        Assert.Equal(esperado.Itens, itens, ComparadorItem400.Instancia);
    }

    [Fact]
    public void Retorno400_LerItens_SemTrailer_FalhaNoFim()
    {
        var linhas = LinhasCnab.Separar(Golden("341_cobranca_400.ret"));
        var semTrailer = EscritorDeArquivo.Montar(linhas.Take(linhas.Count - 1));

        using var leitor = new StringReader(semTrailer);
        var excecao = Assert.Throws<CampoCnabException>(() => LeitorRetorno400.LerItens(leitor).ToList());
        Assert.Contains("trailer", excecao.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Retorno240_TextReaderELerItens_IguaisAoLerString_CobrancaTU()
    {
        var conteudo = Golden("001_cobranca_240.ret");
        var esperado = LeitorRetorno240.Ler(conteudo);

        using var leitor = new StringReader(conteudo);
        var lido = LeitorRetorno240.Ler(leitor);
        using var leitorItens = new StringReader(conteudo);
        var itens = LeitorRetorno240.LerItens(leitorItens).ToList();

        Assert.Equal(LeitorRetorno240.EscreverLinhas(esperado), LeitorRetorno240.EscreverLinhas(lido));
        var todos = esperado.Lotes.SelectMany(l => l.Itens).ToList();
        Assert.Equal(todos.Count, itens.Count);
        for (var i = 0; i < todos.Count; i++)
        {
            Assert.Equal(todos[i].LinhaOriginal, itens[i].LinhaOriginal);
            Assert.Equal(todos[i].LinhaValores, itens[i].LinhaValores);
            Assert.Equal(todos[i].Titulo, itens[i].Titulo);
            Assert.Equal(todos[i].Valores, itens[i].Valores);
        }
    }

    [Fact]
    public void Retorno240_LerItens_PagamentoRecebeAutenticacaoDoZ()
    {
        var conteudo = EscritorDeArquivo.Montar(Cnab240RetornoPagamentoTests.RetornoComAEZ());

        using var leitor = new StringReader(conteudo);
        var itens = LeitorRetorno240.LerItens(leitor).ToList();

        Assert.Equal(2, itens.Count);
        Assert.Equal("PROT2026121600000000042", itens[0].Pagamento!.Autenticacao);
        Assert.Null(itens[1].Pagamento);
    }

    [Fact]
    public void Remessa_GerarEmTextWriter_IgualAGerarString()
    {
        var remessa240 = Milestone3Fixtures.Remessa240(Bancos.BancoDoBrasil);
        var remessa400 = Milestone3Fixtures.Remessa400(Bancos.Itau);

        using var escritor240 = new StringWriter();
        GeradorRemessa240.Gerar(remessa240, escritor240);
        using var escritor400 = new StringWriter();
        GeradorRemessa400.Gerar(remessa400, escritor400);

        Assert.Equal(GeradorRemessa240.Gerar(remessa240), escritor240.ToString());
        Assert.Equal(GeradorRemessa400.Gerar(remessa400), escritor400.ToString());
    }

    [Fact]
    public void CnabEncoding_LeEEscreveLatin1_DescartandoBomUtf8()
    {
        var diretorio = Directory.CreateTempSubdirectory("cnab-encoding-");
        try
        {
            var caminho = Path.Combine(diretorio.FullName, "acentos.txt");
            using (var escritor = CnabEncoding.AbrirEscritor(caminho))
            {
                escritor.Write("JOÃO DA CONCEIÇÃO");
            }

            // Latin-1: um byte por caractere, sem BOM ("Ã" = 0xC3, "Ç" = 0xC7).
            var bytes = File.ReadAllBytes(caminho);
            Assert.Equal(17, bytes.Length);
            Assert.Equal(0xC3, bytes[2]);
            Assert.Equal(0xC7, bytes[14]);

            File.WriteAllBytes(caminho, [0xEF, 0xBB, 0xBF, .. bytes]);
            Assert.Equal("JOÃO DA CONCEIÇÃO", CnabEncoding.LerTexto(caminho));
            using var leitor = CnabEncoding.AbrirLeitor(caminho);
            Assert.Equal("JOÃO DA CONCEIÇÃO", leitor.ReadLine());
        }
        finally
        {
            diretorio.Delete(recursive: true);
        }
    }

    private static string Golden(string nome) =>
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Golden", nome), Encoding.Latin1);

    private sealed class ComparadorItem400 : IEqualityComparer<ItemRetorno400>
    {
        public static readonly ComparadorItem400 Instancia = new();

        public bool Equals(ItemRetorno400? x, ItemRetorno400? y) =>
            x is not null && y is not null
            && x.LinhaOriginal == y.LinhaOriginal
            && x.NossoNumero == y.NossoNumero
            && x.SeuNumero == y.SeuNumero
            && Equals(x.Ocorrencia, y.Ocorrencia)
            && x.Motivos.SequenceEqual(y.Motivos)
            && Equals(x.Valores, y.Valores);

        public int GetHashCode(ItemRetorno400 obj) => obj.LinhaOriginal.GetHashCode(StringComparison.Ordinal);
    }
}
