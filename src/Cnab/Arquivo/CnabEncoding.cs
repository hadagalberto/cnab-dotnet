namespace Cnab.Arquivo;

using System.Text;

/// <summary>
/// Abertura de arquivos CNAB com a codificação certa. Os arquivos são
/// ISO-8859-1 (Latin-1); <c>File.ReadAllText</c> e <c>StreamReader</c> sem
/// codificação explícita usam UTF-8 e corrompem acentos e qualquer byte acima
/// de 0x7F (por exemplo "JOÃO" vira "JO�O").
/// </summary>
public static class CnabEncoding
{
    private static readonly byte[] BomUtf8 = [0xEF, 0xBB, 0xBF];

    /// <summary>Codificação dos arquivos CNAB: ISO-8859-1 (Latin-1), sem BOM.</summary>
    public static Encoding Latin1 => Encoding.Latin1;

    /// <summary>
    /// Lê o arquivo inteiro como texto Latin-1. Um BOM UTF-8 no início é
    /// descartado: o padrão CNAB começa com o código do banco na posição 1.
    /// </summary>
    /// <param name="caminho">Caminho do arquivo.</param>
    /// <returns>Conteúdo textual.</returns>
    public static string LerTexto(string caminho)
    {
        ArgumentNullException.ThrowIfNull(caminho);
        var bytes = File.ReadAllBytes(caminho);
        var inicio = bytes.AsSpan().StartsWith(BomUtf8) ? BomUtf8.Length : 0;
        return Encoding.Latin1.GetString(bytes, inicio, bytes.Length - inicio);
    }

    /// <summary>
    /// Abre o arquivo para leitura linha a linha em Latin-1, sem carregá-lo
    /// inteiro. Um BOM UTF-8 no início é descartado. Use com
    /// <c>LeitorRetorno400.LerItens</c>/<c>LeitorRetorno240.LerItens</c>.
    /// </summary>
    /// <param name="caminho">Caminho do arquivo.</param>
    /// <returns>Leitor posicionado no primeiro byte do conteúdo.</returns>
    public static StreamReader AbrirLeitor(string caminho)
    {
        ArgumentNullException.ThrowIfNull(caminho);
        var fluxo = new FileStream(
            caminho, FileMode.Open, FileAccess.Read, FileShare.Read, bufferSize: 64 * 1024, FileOptions.SequentialScan);
        try
        {
            Span<byte> inicio = stackalloc byte[3];
            var lidos = fluxo.ReadAtLeast(inicio, 3, throwOnEndOfStream: false);
            if (lidos < 3 || !inicio.SequenceEqual(BomUtf8))
            {
                fluxo.Position = 0;
            }

            return new StreamReader(fluxo, Encoding.Latin1, detectEncodingFromByteOrderMarks: false);
        }
        catch
        {
            fluxo.Dispose();
            throw;
        }
    }

    /// <summary>Cria (ou substitui) o arquivo para escrita em Latin-1, sem BOM.</summary>
    /// <param name="caminho">Caminho do arquivo.</param>
    /// <returns>Escritor Latin-1.</returns>
    public static StreamWriter AbrirEscritor(string caminho)
    {
        ArgumentNullException.ThrowIfNull(caminho);
        return new StreamWriter(caminho, append: false, Encoding.Latin1);
    }
}
