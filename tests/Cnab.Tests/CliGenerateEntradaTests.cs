namespace Cnab.Tests;

using System.Text;
using System.Text.Json.Nodes;
using Cnab.Cli;
using Xunit;

/// <summary>
/// Plano de melhorias 2026-12, item 12: <c>cnab generate</c> aceita juros,
/// multa, desconto, abatimento, protesto, sacador/avalista e dados de
/// cooperativa, e grava o arquivo de saída de forma atômica, sem substituir
/// um arquivo existente sem <c>--force</c>. Posições esperadas do FEBRABAN
/// 240 V10.9 (segmento P 118-165 e 181-195, segmento R 66-89) e do manual
/// Sicredi (vetor oficial do nosso número, itens 4.5/10.4).
/// </summary>
public sealed class CliGenerateEntradaTests : IDisposable
{
    private readonly string _diretorio;

    public CliGenerateEntradaTests()
    {
        _diretorio = Path.Combine(Path.GetTempPath(), "cnab-cli-entrada-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_diretorio);
    }

    public void Dispose()
    {
        if (Directory.Exists(_diretorio))
        {
            Directory.Delete(_diretorio, recursive: true);
        }
    }

    [Fact]
    public void Generate_ComJurosMultaDesconto_EscreveCampos()
    {
        var entrada = Exemplo();
        entrada["convenio"] = "1234567";
        entrada["carteiraBb"] = "17";
        entrada["variacaoCarteiraBb"] = "019";
        var titulo = entrada["titulos"]![0]!;
        titulo["carteira"] = "17";
        titulo["nossoNumero"] = "0000000002";
        titulo["juros"] = new JsonObject { ["tipo"] = "ValorDiario", ["valor"] = 0.50m, ["dataInicio"] = "2026-12-21" };
        titulo["multa"] = new JsonObject { ["tipo"] = "Percentual", ["valor"] = 2.00m, ["dataInicio"] = "2026-12-21" };
        titulo["desconto"] = new JsonObject { ["valor"] = 10.00m, ["dataLimite"] = "2026-12-10" };
        titulo["abatimento"] = 5.00m;

        var resultado = Cli.Executar(["generate", Gravar("juros.json", entrada), "--bank", "001", "--layout", "240"]);

        Assert.True(resultado.CodigoSaida == 0, resultado.Texto);
        var linhas = Encoding.Latin1.GetString(resultado.ConteudoBinario!).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        var p = Assert.Single(linhas, l => l[7] == '3' && l[13] == 'P');
        var r = Assert.Single(linhas, l => l[7] == '3' && l[13] == 'R');

        // G072/C018: "1" = valor por dia; data; R$ 0,50 com 2 decimais.
        Assert.Equal("1", Pos(p, 118, 118));
        Assert.Equal("21122026", Pos(p, 119, 126));
        Assert.Equal("000000000000050", Pos(p, 127, 141));

        // C021: "1" = valor fixo até a data informada.
        Assert.Equal("1", Pos(p, 142, 142));
        Assert.Equal("10122026", Pos(p, 143, 150));
        Assert.Equal("000000000001000", Pos(p, 151, 165));
        Assert.Equal("000000000000500", Pos(p, 181, 195));

        // G073: "2" = percentual; G074 data; G075 2,00%.
        Assert.Equal("2", Pos(r, 66, 66));
        Assert.Equal("21122026", Pos(r, 67, 74));
        Assert.Equal("000000000000200", Pos(r, 75, 89));
    }

    [Fact]
    public void Generate_Sicredi240_ComDadosCooperativa()
    {
        // Vetor oficial Sicredi: cooperativa 0165, posto 02, beneficiário
        // 00623, nosso número 07200003 → DV 1. Sem dadosCooperativa a CLI não
        // conseguia gerar remessa Sicredi/Sicoob 240.
        var entrada = Exemplo();
        entrada["cedente"]!["dadosCooperativa"] = new JsonObject
        {
            ["cooperativa"] = "0165",
            ["posto"] = "02",
            ["codigoBeneficiario"] = "00623",
        };
        var titulo = entrada["titulos"]![0]!;
        titulo["carteira"] = "1";
        titulo["nossoNumero"] = "07200003";

        var resultado = Cli.Executar(["generate", Gravar("sicredi.json", entrada), "--bank", "748", "--layout", "240"]);

        Assert.True(resultado.CodigoSaida == 0, resultado.Texto);
        var linhas = Encoding.Latin1.GetString(resultado.ConteudoBinario!).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        var p = Assert.Single(linhas, l => l[7] == '3' && l[13] == 'P');
        Assert.Equal("072000031", Pos(p, 38, 46));
    }

    [Fact]
    public void Generate_SacadorEInstrucoes_ChegamAoRegistro()
    {
        // BB CNAB 400 (CBR641), nota 13: "A" em 88 e CNPJ do sacador em 378-391.
        var entrada = Exemplo();
        entrada["convenio"] = "1234567";
        entrada["variacaoCarteiraBb"] = "019";
        var titulo = entrada["titulos"]![0]!;
        titulo["carteira"] = "17";
        titulo["sacadorAvalista"] = new JsonObject { ["nome"] = "EMITENTE LTDA", ["documento"] = "00.000.000/0001-91" };
        titulo["protesto"] = new JsonObject { ["tipo"] = "ProtestarDiasCorridos", ["dias"] = 15 };

        var resultado = Cli.Executar(["generate", Gravar("sacador.json", entrada), "--bank", "1", "--layout", "400"]);

        Assert.True(resultado.CodigoSaida == 0, resultado.Texto);
        var detalhe = Encoding.Latin1.GetString(resultado.ConteudoBinario!).Split("\r\n")[1];
        Assert.Equal("A", Pos(detalhe, 88, 88));
        Assert.Equal("15", Pos(detalhe, 157, 158));
        Assert.Equal("CNPJ00000000000191", Pos(detalhe, 374, 391));
    }

    [Fact]
    public void Generate_SaidaExistente_SemForce_Falha()
    {
        var destino = Path.Combine(_diretorio, "remessa.rem");
        File.WriteAllText(destino, "REMESSA ANTERIOR", Encoding.Latin1);

        var resultado = Cli.Executar([
            "generate", ExemploOriginal(), "--bank", "237", "--layout", "400", "--output", destino,
        ]);

        Assert.Equal(1, resultado.CodigoSaida);
        Assert.Contains("--force", resultado.Texto, StringComparison.Ordinal);
        Assert.Equal("REMESSA ANTERIOR", File.ReadAllText(destino, Encoding.Latin1));
        Assert.Single(Directory.GetFiles(_diretorio));
    }

    [Fact]
    public void Generate_SaidaExistente_ComForce_Substitui()
    {
        var destino = Path.Combine(_diretorio, "remessa.rem");
        File.WriteAllText(destino, "REMESSA ANTERIOR", Encoding.Latin1);

        var resultado = Cli.Executar([
            "generate", ExemploOriginal(), "--bank", "237", "--layout", "400", "--output", destino, "--force",
        ]);

        Assert.Equal(0, resultado.CodigoSaida);
        var linhas = File.ReadAllText(destino, Encoding.Latin1).Split("\r\n", StringSplitOptions.RemoveEmptyEntries);
        Assert.All(linhas, l => Assert.Equal(400, l.Length));
        Assert.Equal("01REMESSA", linhas[0][..9]);

        // Nenhum temporário fica para trás.
        Assert.Single(Directory.GetFiles(_diretorio));
    }

    [Fact]
    public void Generate_DiretorioInexistente_FalhaSemDeixarArquivo()
    {
        var destino = Path.Combine(_diretorio, "nao-existe", "remessa.rem");

        var resultado = Cli.Executar([
            "generate", ExemploOriginal(), "--bank", "237", "--layout", "400", "--output", destino,
        ]);

        Assert.Equal(1, resultado.CodigoSaida);
        Assert.False(File.Exists(destino));
        Assert.Empty(Directory.GetFiles(_diretorio, "*", SearchOption.AllDirectories));
    }

    private static string ExemploOriginal() => Path.Combine(AppContext.BaseDirectory, "examples", "titulos.json");

    private static JsonNode Exemplo() => JsonNode.Parse(File.ReadAllText(ExemploOriginal(), Encoding.UTF8))!;

    // Posições do manual (base 1, inclusivas).
    private static string Pos(string linha, int inicio, int fim) => linha.Substring(inicio - 1, fim - inicio + 1);

    private string Gravar(string nome, JsonNode conteudo)
    {
        var caminho = Path.Combine(_diretorio, nome);
        File.WriteAllText(caminho, conteudo.ToJsonString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        return caminho;
    }
}
