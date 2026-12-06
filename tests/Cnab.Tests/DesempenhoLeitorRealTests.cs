namespace Cnab.Tests;

using System.Diagnostics;
using System.Globalization;
using System.Text;
using Cnab.Layouts.Cnab400;
using Xunit;

/// <summary>
/// Plano de melhorias 2026-12, item 9: desempenho do leitor real (não de um
/// registro sintético). Um <see cref="TextReader"/> gera 999.999 linhas
/// de detalhe do Itaú (linha 2 de <c>Golden/341_cobranca_400.ret</c> com novo
/// sequencial) sob demanda, de modo que a memória medida é a do leitor.
/// </summary>
public class DesempenhoLeitorRealTests
{
    // 999.997 detalhes + header + trailer = 999.999 linhas, o máximo que o
    // sequencial de 6 posições (395-400) admite: "um milhão de linhas" na
    // prática.
    private const int QuantidadeDetalhes = 999_997;

    /// <summary>
    /// Limite de alocação por linha. O plano pedia menos de 1 KB por linha,
    /// mas só a linha de 400 posições já ocupa 824 bytes como string .NET
    /// (UTF-16) antes de qualquer parse, e o item a guarda em
    /// <c>LinhaOriginal</c> para o round-trip byte a byte; o registro tipado
    /// do Itaú (47 campos) e o item somam cerca de 1,2 KB. Medido em
    /// 2026-12-03 (net10.0, Release): cerca de 2.000 bytes por linha, contra
    /// 3.300 de <c>Ler(string)</c> antes desta mudança. O limite protege
    /// contra a volta ao custo antigo; o critério de 1 KB ficou PARTIAL em
    /// docs/IMPROVEMENTS-2026-12.md.
    /// </summary>
    private const int LimiteBytesPorLinha = 2_500;

    private static readonly TimeSpan LimiteGeneroso = TimeSpan.FromSeconds(60);

    [Fact]
    [Trait("Categoria", "Desempenho")]
    public void Retorno400_UmMilhaoDeLinhas_ViaTextReader()
    {
        var golden = File.ReadAllLines(
            Path.Combine(AppContext.BaseDirectory, "Golden", "341_cobranca_400.ret"), Encoding.Latin1);
        using var leitor = new RetornoSintetico400(golden[0], golden[1], golden[^1], QuantidadeDetalhes);

        // Medido na thread atual: os outros testes rodam em paralelo e não
        // entram na conta.
        var antes = GC.GetAllocatedBytesForCurrentThread();
        var cronometro = Stopwatch.StartNew();
        var quantidade = 0;
        decimal soma = 0;
        ItemRetorno400? ultimo = null;
        foreach (var item in LeitorRetorno400.LerItens(leitor))
        {
            quantidade++;
            soma += item.Valores!.ValorTitulo;
            ultimo = item;
        }

        cronometro.Stop();
        var porLinha = (GC.GetAllocatedBytesForCurrentThread() - antes) / (double)(QuantidadeDetalhes + 2);

        Assert.Equal(QuantidadeDetalhes, quantidade);
        // Itaú CNAB 400 (jan/2017), detalhe: 086–093 = nosso número, 153–165 = valor em centavos.
        // O detalhe sintético contém 98712345 e 0000000150050 nessas posições.
        Assert.Equal(1500.50m * QuantidadeDetalhes, soma);
        Assert.Equal(QuantidadeDetalhes + 1, ultimo!.Sequencial);
        Assert.Equal("98712345", ultimo.NossoNumero);
        if (Environment.GetEnvironmentVariable("CNAB_VERIFICAR_TEMPO") == "1")
        {
            Assert.True(
                cronometro.Elapsed < LimiteGeneroso,
                $"Leitura de {QuantidadeDetalhes:N0} linhas levou {cronometro.Elapsed.TotalSeconds:F2}s.");
        }
        Assert.True(
            porLinha < LimiteBytesPorLinha,
            $"Alocou {porLinha:F0} bytes por linha (limite {LimiteBytesPorLinha}).");
    }

    /// <summary>Gera o arquivo linha a linha, sem guardá-lo em memória.</summary>
    private sealed class RetornoSintetico400(string header, string detalhe, string trailer, int detalhes) : TextReader
    {
        private int _proxima;

        public override string? ReadLine()
        {
            var indice = _proxima++;
            if (indice == 0)
            {
                return header;
            }

            if (indice <= detalhes + 1)
            {
                return Numerar(indice <= detalhes ? detalhe : trailer, indice + 1);
            }

            return null;
        }

        // Posições 395-400: número sequencial do registro.
        private static string Numerar(string modelo, int sequencial) =>
            string.Create(400, (modelo, sequencial), static (destino, estado) =>
            {
                estado.modelo.AsSpan(0, 394).CopyTo(destino);
                estado.sequencial.TryFormat(destino[394..], out _, "000000", CultureInfo.InvariantCulture);
            });
    }
}
