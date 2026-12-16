namespace Cnab.Tests;

using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Cnab.Cli;

public sealed class ReadmeExamplesTests : IDisposable
{
    private readonly DirectoryInfo _pasta = Directory.CreateTempSubdirectory("cnab-readme-");

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExemploRemessa400_DoReadme_ProduzArquivoComTresRegistrosDe400Posicoes(bool ingles)
    {
        using var saida = new StringWriter();
        if (ingles)
        {
            ExemplosEn.Exemplo0.Executar(_pasta.FullName, saida);
        }
        else
        {
            ExemplosPt.Exemplo0.Executar(_pasta.FullName, saida);
        }

        // Bradesco 4008-524-0121: header, detalhe e trailer de 400 bytes, com CRLF.
        var bytes = File.ReadAllBytes(Path.Combine(_pasta.FullName, "remessa.rem"));
        Assert.Equal(3 * (400 + 2), bytes.Length);
        var linhas = Encoding.Latin1.GetString(bytes).Split("\r\n");
        Assert.Equal(4, linhas.Length);
        Assert.All(linhas[..3], linha => Assert.Equal(400, linha.Length));
        Assert.Empty(linhas[3]);
        Assert.Contains("BRADESCO", linhas[0], StringComparison.Ordinal);
        Assert.Equal("0000000150050", linhas[1].Substring(126, 13));
        Assert.Equal('9', linhas[2][0]);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExemploLeituraRetorno_DoReadme_LeOsDoisLayouts(bool ingles)
    {
        File.Copy(Golden("341_cobranca_400.ret"), Path.Combine(_pasta.FullName, "retorno.ret"));
        File.Copy(Golden("001_cobranca_240.ret"), Path.Combine(_pasta.FullName, "retorno240.ret"));
        using var saida = new StringWriter();
        if (ingles)
        {
            ExemplosEn.Exemplo1.Executar(_pasta.FullName, saida);
        }
        else
        {
            ExemplosPt.Exemplo1.Executar(_pasta.FullName, saida);
        }

        // Itaú CNAB 400 §3.2: nosso número 86–93, movimento 109–110.
        // FEBRABAN 10.9 C044: o movimento de liquidação do exemplo BB é 06.
        var linhas = saida.ToString().Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);
        Assert.Equal(2, linhas.Length);
        Assert.StartsWith("98712345:", linhas[0], StringComparison.Ordinal);
        Assert.EndsWith(": 06", linhas[1], StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("README.md")]
    [InlineData("README.en.md")]
    public void ExemplosCli_DoReadme_ExecutamComOsArgumentosDocumentados(string readme)
    {
        var markdown = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "docs", readme));
        var comandos = Regex.Matches(markdown,
            @"(?m)^dotnet run --project src/Cnab\.Cli --framework net10\.0 -- \\\r?\n  ([^\r\n]+)");
        Assert.Equal(new[] { "validate", "parse", "inspect", "generate" },
            comandos.Select(comando => comando.Groups[1].Value.Split(' ')[0]));
        foreach (Match comando in comandos)
        {
            var args = comando.Groups[1].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            args[1] = args[1].StartsWith("tests/Cnab.Tests/Golden/", StringComparison.Ordinal)
                ? Golden(Path.GetFileName(args[1]))
                : Path.Combine(AppContext.BaseDirectory, args[1]);
            if (args[0] == "generate")
            {
                args[^1] = Path.Combine(_pasta.FullName, args[^1]);
            }

            var resultado = Cli.Executar(args);
            Assert.True(resultado.CodigoSaida == 0, resultado.Texto);
            switch (args[0])
            {
                case "validate":
                    Assert.Contains("4 registro(s)", resultado.Texto, StringComparison.Ordinal);
                    break;
                case "parse":
                    using (var json = JsonDocument.Parse(resultado.Texto))
                    {
                        Assert.Equal("06", json.RootElement.GetProperty("itens")[0].GetProperty("ocorrencia").GetProperty("codigo").GetString());
                    }
                    break;
                case "inspect":
                    Assert.Contains("077-079", resultado.Texto, StringComparison.Ordinal);
                    break;
                case "generate":
                    Assert.Equal(1206, new FileInfo(args[^1]).Length);
                    break;
            }
        }
    }

    public void Dispose() => _pasta.Delete(recursive: true);

    private static string Golden(string nome) => Path.Combine(AppContext.BaseDirectory, "Golden", nome);
}
