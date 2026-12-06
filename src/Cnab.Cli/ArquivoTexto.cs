namespace Cnab.Cli;

using System.Security;
using System.Text;

/// <summary>Leitura e escrita de arquivos CNAB em Latin-1 (sem BOM).</summary>
public static class ArquivoTexto
{
    private static readonly byte[] BomUtf8 = [0xEF, 0xBB, 0xBF];
    internal const int LimiteJsonCli = 64 * 1024 * 1024;

    /// <summary>
    /// Lê um arquivo como texto Latin-1. Um BOM UTF-8 no início é descartado:
    /// editores e ferramentas de texto costumam inseri-lo, mas o padrão CNAB
    /// começa com o código do banco na posição 1 e não admite prefixos.
    /// </summary>
    /// <param name="caminho">Caminho do arquivo.</param>
    /// <returns>Conteúdo textual.</returns>
    public static string Ler(string caminho)
    {
        var bytes = File.ReadAllBytes(caminho);
        var inicio = bytes.AsSpan().StartsWith(BomUtf8) ? BomUtf8.Length : 0;
        return Encoding.Latin1.GetString(bytes, inicio, bytes.Length - inicio);
    }

    /// <summary>Converte conteúdo CNAB em bytes Latin-1, sem BOM.</summary>
    /// <param name="conteudo">Conteúdo do arquivo.</param>
    /// <returns>Bytes prontos para gravação.</returns>
    public static byte[] ParaBytes(string conteudo) => Encoding.Latin1.GetBytes(conteudo);

    /// <summary>
    /// Lê um arquivo JSON como UTF-8 estrito (com ou sem BOM). JSON é UTF-8
    /// por definição; ler como Latin-1 transformaria "JOÃO" em "JOAO" e
    /// "CONCEIÇÃO" em "CONCEIA A O" (item 6 do marco 2026-12).
    /// </summary>
    /// <param name="caminho">Caminho do arquivo.</param>
    /// <returns>Conteúdo textual decodificado.</returns>
    /// <exception cref="DecoderFallbackException">Bytes inválidos para UTF-8.</exception>
    public static string LerUtf8(string caminho)
    {
        return DecodificarUtf8(File.ReadAllBytes(caminho));
    }

    private static string DecodificarUtf8(byte[] bytes)
    {
        var inicio = bytes.AsSpan().StartsWith(BomUtf8) ? BomUtf8.Length : 0;
        var utf8 = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);
        return utf8.GetString(bytes, inicio, bytes.Length - inicio);
    }

    /// <summary>
    /// Lê um JSON UTF-8 convertendo falhas de E/S, de caminho e de codificação
    /// em erro de dados da CLI (código 1), nunca em exceção não capturada.
    /// </summary>
    /// <param name="caminho">Caminho informado pelo usuário.</param>
    /// <param name="conteudo">Conteúdo lido quando bem-sucedido.</param>
    /// <param name="erro">Mensagem amigável quando falha.</param>
    /// <returns><see langword="true"/> quando a leitura termina com sucesso.</returns>
    public static bool TentarLerUtf8(string? caminho, out string conteudo, out string erro)
        => TentarLerUtf8(caminho, tamanhoMaximo: null, out conteudo, out erro);

    internal static bool TentarLerUtf8(string? caminho, int? tamanhoMaximo, out string conteudo, out string erro)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(caminho))
            {
                throw new ArgumentException("O caminho não pode ser vazio.", nameof(caminho));
            }

            conteudo = tamanhoMaximo is { } limite ? LerUtf8Limitado(caminho, limite) : LerUtf8(caminho);
            erro = string.Empty;
            return true;
        }
        catch (Exception ex) when (EhFalhaDeArquivo(ex) || ex is DecoderFallbackException)
        {
            conteudo = string.Empty;
            erro = ex is DecoderFallbackException
                ? $"Não foi possível ler '{caminho}': o arquivo não é UTF-8 válido ({ex.Message})."
                : $"Não foi possível ler '{caminho}': {ex.Message}";
            return false;
        }
    }

    private static string LerUtf8Limitado(string caminho, int limite)
    {
        using var fluxo = File.OpenRead(caminho);
        var tamanho = fluxo.Length;
        if (tamanho > limite)
        {
            throw new IOException($"O JSON de entrada excede {limite / (1024 * 1024)} MiB.");
        }

        var bytes = new byte[(int)tamanho];
        fluxo.ReadExactly(bytes);
        if (fluxo.ReadByte() != -1)
        {
            throw new IOException("O JSON de entrada foi ampliado durante a leitura.");
        }

        return DecodificarUtf8(bytes);
    }

    /// <summary>
    /// Lê um arquivo convertendo qualquer falha de E/S ou de caminho em erro
    /// de dados da CLI (código 1), nunca em exceção não capturada.
    /// </summary>
    /// <param name="caminho">Caminho informado pelo usuário.</param>
    /// <param name="conteudo">Conteúdo lido quando bem-sucedido.</param>
    /// <param name="erro">Mensagem amigável quando falha.</param>
    /// <returns><see langword="true"/> quando a leitura termina com sucesso.</returns>
    public static bool TentarLer(string? caminho, out string conteudo, out string erro)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(caminho))
            {
                throw new ArgumentException("O caminho não pode ser vazio.", nameof(caminho));
            }

            conteudo = Ler(caminho);
            erro = string.Empty;
            return true;
        }
        catch (Exception ex) when (EhFalhaDeArquivo(ex))
        {
            conteudo = string.Empty;
            erro = $"Não foi possível ler '{caminho}': {ex.Message}";
            return false;
        }
    }

    /// <summary>
    /// Grava bytes convertendo qualquer falha de E/S ou de caminho em erro de
    /// dados da CLI (código 1), nunca em exceção não capturada.
    /// </summary>
    /// <remarks>
    /// A gravação é atômica: os bytes vão para um arquivo temporário na mesma
    /// pasta, que só então substitui o destino. Uma falha no meio nunca deixa
    /// uma remessa truncada no caminho final.
    /// </remarks>
    /// <param name="caminho">Caminho de destino.</param>
    /// <param name="bytes">Bytes a gravar.</param>
    /// <param name="sobrescrever">Substitui um arquivo existente (opção --force).</param>
    /// <param name="erro">Mensagem amigável quando falha.</param>
    /// <returns><see langword="true"/> quando a gravação termina com sucesso.</returns>
    public static bool TentarGravar(string? caminho, byte[] bytes, bool sobrescrever, out string erro)
    {
        string? temporario = null;
        try
        {
            if (string.IsNullOrWhiteSpace(caminho))
            {
                throw new ArgumentException("O caminho não pode ser vazio.", nameof(caminho));
            }

            if (!sobrescrever && File.Exists(caminho))
            {
                erro = $"O arquivo '{caminho}' já existe; use --force para substituí-lo.";
                return false;
            }

            temporario = $"{caminho}.{Guid.NewGuid():N}.tmp";
            File.WriteAllBytes(temporario, bytes);
            File.Move(temporario, caminho, overwrite: sobrescrever);
            temporario = null;
            erro = string.Empty;
            return true;
        }
        catch (Exception ex) when (EhFalhaDeArquivo(ex))
        {
            erro = $"Não foi possível gravar '{caminho}': {ex.Message}";
            return false;
        }
        finally
        {
            if (temporario is not null)
            {
                try
                {
                    File.Delete(temporario);
                }
                catch (Exception ex) when (EhFalhaDeArquivo(ex))
                {
                    // O temporário fica para trás; o destino não foi tocado.
                }
            }
        }
    }

    internal static bool EhFalhaDeArquivo(Exception ex) =>
        ex is IOException or UnauthorizedAccessException or ArgumentException
            or NotSupportedException or SecurityException;
}
