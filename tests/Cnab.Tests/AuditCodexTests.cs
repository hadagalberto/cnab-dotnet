namespace Cnab.Tests;

using System.Text;
using Cnab.Arquivo;
using Cnab.Cli;
using Cnab.Layouts.Cnab240;
using Cnab.Layouts.Cnab400;
using Cnab.Modelo;

public sealed class AuditCodexTests : IDisposable
{
    private readonly string _diretorio = Directory.CreateTempSubdirectory("cnab-audit-").FullName;

    [Fact]
    public void Generate_RecusaElementoNuloSemAlterarSaida()
    {
        // RFC 8259 §3 permite null no JSON, mas um título do esquema documentado deve ser um objeto.
        var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "examples", "titulos.json")))!;
        json["titulos"]!.AsArray()[0] = null;
        var entrada = Gravar("titulos.json", json.ToJsonString());
        var saida = Gravar("remessa.rem", "arquivo anterior");

        var resultado = Cli.Executar(["generate", entrada, "--bank", "237", "--layout", "400", "--output", saida, "--force"]);

        Assert.Equal(1, resultado.CodigoSaida);
        Assert.Contains("titulos[0]", resultado.Texto, StringComparison.Ordinal);
        Assert.Equal("arquivo anterior", File.ReadAllText(saida));
        Assert.Equal(2, Directory.GetFiles(_diretorio).Length);
    }

    [Fact]
    public void Generate_ValorAcimaDaLarguraReportaCampoSemOverflow()
    {
        // Bradesco 4008-524-0121, detalhe 1, posições 127–139: 13 dígitos com centavos implícitos.
        var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "examples", "titulos.json")))!;
        json["titulos"]![0]!["valor"] = decimal.MaxValue;

        var entrada = Gravar("titulos.json", json.ToJsonString());
        var resultado = Cli.Executar(["generate", entrada, "--bank", "237", "--layout", "400"]);

        Assert.Equal(1, resultado.CodigoSaida);
        Assert.Contains("127-139", resultado.Texto, StringComparison.Ordinal);
        Assert.Null(resultado.ConteudoBinario);
    }

    [Fact]
    public void Generate_RecusaJsonAcimaDoLimiteAntesDaDecodificacao()
    {
        // RFC 8259 §9 permite limitar o tamanho do texto JSON. A posição final
        // do arquivo é suficiente para testar a fronteira sem montar um texto em memória.
        var entrada = Path.Combine(_diretorio, "grande.json");
        using (var dados = File.Create(entrada))
        {
            dados.SetLength((64L * 1024 * 1024) + 1);
        }

        var resultado = Cli.Executar(["generate", entrada, "--bank", "237", "--layout", "400"]);
        Assert.Equal(1, resultado.CodigoSaida);
        Assert.Contains("64 MiB", resultado.Texto, StringComparison.Ordinal);
        Assert.Null(resultado.ConteudoBinario);
    }

    [Theory]
    [InlineData("9223372036854775807", long.MaxValue)]
    [InlineData("9223372036854775808", null)]
    public void Motor_ValidaFaixaDoInteiroSemDarVolta(string digitos, long? esperado)
    {
        // Int64.MaxValue é 2^63 − 1. O próximo número não cabe no tipo CLR do campo.
        var linha = digitos.PadRight(240);
        if (esperado is not null)
        {
            Assert.Equal(esperado, RegistroCnab<RegistroInteiroLargo>.Ler(linha).Valor);
            return;
        }

        var erro = Assert.Throws<CampoCnabException>(() => RegistroCnab<RegistroInteiroLargo>.Ler(linha, 4));
        Assert.Equal("Valor", erro.Campo);
        Assert.Equal(4, erro.Linha);
        Assert.Equal(1, erro.Coluna);
    }

    [Fact]
    public void Motor_DecimalLargoNaoDependeDaFaixaDoInt64()
    {
        // 20 dígitos com duas casas implícitas deixam 18 dígitos na parte inteira.
        const decimal valor = 999_999_999_999_999_999.99m;
        var texto = new string('9', 20).PadRight(240);
        Assert.Equal(valor, RegistroCnab<RegistroDecimalLargo>.Ler(texto).Valor);
        Assert.Equal(texto, RegistroCnab<RegistroDecimalLargo>.Escrever(new RegistroDecimalLargo { Valor = valor }));
    }

    [Theory]
    [InlineData(1999)]
    [InlineData(2100)]
    public void Motor_DataDdMmAaRecusaAnoQuePerderiaOSeculo(int ano)
    {
        // DDMMAA só contém dois algarismos para o ano. O leitor usa 2000–2099,
        // então 31/12/1999 e 31/12/2100 voltariam como datas de outro século.
        var registro = new RegistroDataCurta { Data = new DateOnly(ano, 12, 31) };
        var erro = Assert.Throws<CampoCnabException>(() => RegistroCnab<RegistroDataCurta>.Escrever(registro));
        Assert.Equal("Data", erro.Campo);
        Assert.Equal(1, erro.Coluna);
    }

    [Theory]
    [InlineData("+5511x999999999")]
    [InlineData("+551199999999\u0669")]
    [InlineData("pix\t@exemplo.invalid")]
    [InlineData("pix@-exemplo.invalid")]
    public void ChavePix_RecusaTelefoneOuEmailMalformado(string chave)
    {
        // Banco Central, API do DICT, seção Chave (PHONE/EMAIL).
        // https://www.bcb.gov.br/content/estabilidadefinanceira/pix/API-DICT.html
        Assert.Throws<ArgumentException>(() => ChavePix.Criar(chave));
    }

    [Theory]
    [InlineData("A11144477735")]
    [InlineData("111.444.777-35\0")]
    [InlineData("00-000-000/0001.91")]
    public void DocumentoFiscal_RecusaEntradaQueMudariaAoDescartarCaracteres(string valor)
    {
        // CPF usa 11 dígitos e a máscara 000.000.000-00. O CNPJ numérico usa
        // 14 dígitos e a máscara 00.000.000/0000-00 (RFB, Anexo XV da IN 2119).
        // https://normas.receita.fazenda.gov.br/sijut2consulta/anexoOutros.action?idArquivoBinario=76204
        Assert.False(DocumentoFiscal.EhValido(valor));
        Assert.Throws<ArgumentException>(() => new DocumentoFiscal(valor));
    }

    [Fact]
    public void Retorno240_RecusaTrailerDuplicadoEmAmbosOsLeitores()
    {
        // FEBRABAN V10.9 §2: um único trailer do arquivo encerra a sequência de lotes.
        var linhas = File.ReadAllLines(Golden("001_cobranca_240.ret"), Encoding.Latin1);
        var conteudo = string.Join("\r\n", linhas.Append(linhas[^1])) + "\r\n";

        var completo = Assert.Throws<CampoCnabException>(() => LeitorRetorno240.Ler(conteudo));
        using var leitor = new StringReader(conteudo);
        var streaming = Assert.Throws<CampoCnabException>(() => LeitorRetorno240.LerItens(leitor).ToList());
        Assert.Equal(linhas.Length + 1, completo.Linha);
        Assert.Equal(completo.Message, streaming.Message);
    }

    [Theory]
    [InlineData(0, "341", 1)]
    [InlineData(3, "0002", 4)]
    public void Retorno240_RecusaDetalheDeOutroBancoOuLote(int inicio, string controle, int coluna)
    {
        // FEBRABAN V10.9 G001/G002: banco e lote nos detalhes identificam o lote aberto.
        var linhas = File.ReadAllLines(Golden("001_cobranca_240.ret"), Encoding.Latin1);
        linhas[2] = linhas[2][..inicio] + controle + linhas[2][(inicio + controle.Length)..];
        var erro = Assert.Throws<CampoCnabException>(() => LeitorRetorno240.Ler(string.Join('\n', linhas)));
        Assert.Equal(3, erro.Linha);
        Assert.Equal(coluna, erro.Coluna);
    }

    [Fact]
    public void Retorno240_StreamingLiberaDetalheOpacoSemAguardarProximoPrincipal()
    {
        // FEBRABAN V10.9 §3.2: um Y de cobrança complementa o lote e é preservado como registro bruto.
        // A linha seguinte é deliberadamente inválida para verificar quando o primeiro item é liberado.
        var linhas = File.ReadAllLines(Golden("001_cobranca_240.ret"), Encoding.Latin1);
        var auxiliar = linhas[2][..13] + "Y" + new string(' ', 226);
        using var leitor = new StringReader(string.Join('\n', linhas[0], linhas[1], auxiliar, "inválida"));
        using var itens = LeitorRetorno240.LerItens(leitor).GetEnumerator();
        Assert.True(itens.MoveNext());
        Assert.Equal(auxiliar, itens.Current.LinhaOriginal);
        Assert.Throws<TamanhoRegistroException>(() => itens.MoveNext());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Retorno400_RecusaRemessaComoRetorno(bool streaming)
    {
        // Itaú CNAB 400 (jan/2017), §§3.1 e 3.2: posição 2 = 1 na remessa, 2 no retorno.
        var linhas = File.ReadAllLines(Golden("341_cobranca_400.ret"), Encoding.Latin1);
        linhas[0] = "01" + linhas[0][2..];
        var conteudo = string.Join('\n', linhas);

        using var leitor = new StringReader(conteudo);
        var erro = streaming
            ? Assert.Throws<CampoCnabException>(() => LeitorRetorno400.LerItens(leitor).ToList())
            : Assert.Throws<CampoCnabException>(() => LeitorRetorno400.Ler(conteudo));
        Assert.Equal(1, erro.Linha);
        Assert.Equal(2, erro.Coluna);
    }

    [Theory]
    [InlineData(1, 17, "000000", "lotes")]
    [InlineData(2, 17, "000000", "lote")]
    public void Validate_RecusaContagensIncorretasEmRemessa240(int doFim, int inicio, string valor, string diagnostico)
    {
        // FEBRABAN V10.9 G056/G057: trailer de arquivo conta os lotes e trailer de lote conta seus registros.
        var linhas = File.ReadAllLines(Golden("001_cobranca_240.rem"), Encoding.Latin1);
        var linha = linhas[^doFim];
        linhas[^doFim] = linha[..inicio] + valor + linha[(inicio + valor.Length)..];
        var resultado = Cli.Executar(["validate", Gravar("remessa.rem", string.Join('\n', linhas))]);

        Assert.Equal(1, resultado.CodigoSaida);
        Assert.Contains(diagnostico, resultado.Texto, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_RecusaSomatoriaDePagamentosIncorreta()
    {
        // FEBRABAN V10.9 §3.1.2, campos G057/G058: a soma em 24–41 pertence ao lote.
        var linhas = File.ReadAllLines(Golden("077_pagamento_240.rem"), Encoding.Latin1);
        linhas[^2] = linhas[^2][..23] + new string('0', 18) + linhas[^2][41..];
        var resultado = Cli.Executar(["validate", Gravar("pagamento.rem", string.Join('\n', linhas))]);
        Assert.Equal(1, resultado.CodigoSaida);
        Assert.Contains("24-41", resultado.Texto, StringComparison.Ordinal);
    }

    [Fact]
    public void Validate_Inter400_ContaBoletosEmVezDeTodasAsLinhas()
    {
        // Inter CNAB 400 V2.2 §4.5: posições 2–7 contam somente os registros de boleto.
        // https://s3.sa-east-1.amazonaws.com/static.bancointer.com.br/openbanking/cnab/manual/manual.pdf#page=12
        var linhas = File.ReadAllLines(Golden("077_cobranca_400.rem"), Encoding.Latin1);
        Assert.Equal(0, Cli.Executar(["validate", Golden("077_cobranca_400.rem")]).CodigoSaida);
        linhas[^1] = "9000000" + linhas[^1][7..];
        var resultado = Cli.Executar(["validate", Gravar("inter.rem", string.Join('\n', linhas))]);
        Assert.Equal(1, resultado.CodigoSaida);
        Assert.Contains("boletos", resultado.Texto, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Gravar_SemForcePermiteUmUnicoVencedorEmConcorrencia()
    {
        // Sem sobrescrita, duas criações concorrentes no mesmo caminho não podem ambas vencer.
        var caminho = Path.Combine(_diretorio, "concorrencia.rem");
        var resultados = await Task.WhenAll(Enumerable.Range(1, 8).Select(i => Task.Run(() =>
        {
            var bytes = Enumerable.Repeat((byte)i, 1024).ToArray();
            return (Gravou: ArquivoTexto.TentarGravar(caminho, bytes, sobrescrever: false, out _), Bytes: bytes);
        })));
        var vencedor = Assert.Single(resultados, r => r.Gravou);
        Assert.Equal(vencedor.Bytes, File.ReadAllBytes(caminho));
        Assert.Equal(caminho, Assert.Single(Directory.GetFiles(_diretorio)));
    }

    [Theory]
    [InlineData("validate")]
    [InlineData("inspect")]
    [InlineData("parse")]
    public void Cli_RejeitaLinhaGiganteSemDevolverConteudo(string comando)
    {
        // O maior registro do SPEC tem 400 posições, mesmo sem delimitador final.
        var entrada = Gravar("entrada.cnab", new string('7', 1024 * 1024));
        var resultado = Cli.Executar([comando, entrada]);
        Assert.Equal(1, resultado.CodigoSaida);
        Assert.Contains("linha 1", resultado.Texto, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("mais de 400", resultado.Texto, StringComparison.Ordinal);
        Assert.InRange(resultado.Texto.Length, 1, 200);
    }

    private static string Golden(string nome) => Path.Combine(AppContext.BaseDirectory, "Golden", nome);

    private string Gravar(string nome, string conteudo)
    {
        var caminho = Path.Combine(_diretorio, nome);
        File.WriteAllText(caminho, conteudo, Encoding.UTF8);
        return caminho;
    }

    public void Dispose() => Directory.Delete(_diretorio, recursive: true);

    [RegistroCnab(240)]
    public sealed class RegistroInteiroLargo
    {
        [CampoCnab("Valor", 1, 19, TipoCampo.Numerico)]
        public long Valor { get; init; }
    }

    [RegistroCnab(240)]
    public sealed class RegistroDecimalLargo
    {
        [CampoCnab("Valor", 1, 20, TipoCampo.NumericoDecimal, decimais: 2)]
        public decimal Valor { get; init; }
    }

    [RegistroCnab(240)]
    public sealed class RegistroDataCurta
    {
        [CampoCnab("Data", 1, 6, TipoCampo.DataDdMmAa)]
        public DateOnly Data { get; init; }
    }
}
