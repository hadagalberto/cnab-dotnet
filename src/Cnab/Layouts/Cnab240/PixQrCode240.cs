namespace Cnab.Layouts.Cnab240;

using System.Globalization;
using System.Text;
using Cnab.Modelo;

// BCB, Manual de Padrões para Iniciação do Pix, §2 (BR Code).
// https://www.bcb.gov.br/content/estabilidadefinanceira/pix/Regulamento_Pix/II_ManualdePadroesparaIniciacaodoPix.pdf
// FEBRABAN V10.11, §3.1.3 e G102: chave ou URL e TXID no J-52 Pix.
internal sealed record PixQrCode240(string Endereco, string TxId, decimal? ValorEstatico)
{
    internal static PixQrCode240 Ler(string payload)
    {
        // IDs de dois dígitos são únicos e cada valor ocupa até 99 posições.
        if (payload.Length is < 8 or > 10_300 || !payload.AsSpan(payload.Length - 8, 4).SequenceEqual("6304")
            || !ushort.TryParse(payload.AsSpan(payload.Length - 4), NumberStyles.AllowHexSpecifier,
                CultureInfo.InvariantCulture, out var crc) || crc != CalcularCrc(payload[..^4]))
        {
            throw new ArgumentException("BR Code Pix com formato ou CRC inválido.", nameof(payload));
        }

        var campos = LerCampos(payload);
        if (campos.GetValueOrDefault(0) != "01" || campos.GetValueOrDefault(53) != "986"
            || campos.GetValueOrDefault(58) != "BR")
        {
            throw new ArgumentException("BR Code Pix exige formato 01, moeda 986 e país BR.", nameof(payload));
        }

        string? endereco = null;
        var estatico = false;
        foreach (var (id, valor) in campos)
        {
            if (id is < 26 or > 51)
            {
                continue;
            }

            var conta = LerCampos(valor);
            if (!string.Equals(conta.GetValueOrDefault(0), "br.gov.bcb.pix", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            var chave = conta.GetValueOrDefault(1);
            var url = conta.GetValueOrDefault(25);
            if (endereco is not null || (chave is null) == (url is null))
            {
                throw new ArgumentException("BR Code Pix exige uma única chave ou URL de pagamento.", nameof(payload));
            }

            if (url is not null && (url.Any(c => c is < '!' or > '~') || !Uri.IsWellFormedUriString("https://" + url, UriKind.Absolute)
                || !Uri.TryCreate("https://" + url, UriKind.Absolute, out var destino) || destino.UserInfo.Length != 0
                || destino.AbsolutePath.Length <= 1 || destino.Fragment.Length != 0))
            {
                throw new ArgumentException("URL de pagamento Pix inválida.", nameof(payload));
            }

            endereco = url ?? ChavePix.Criar(chave!).Valor;
            estatico = url is null;
        }

        if (endereco is null || endereco.Length > 79)
        {
            throw new ArgumentException("Chave ou URL do BR Code Pix ausente ou acima de 79 posições.", nameof(payload));
        }

        var referencia = campos.TryGetValue(62, out var adicionais) ? LerCampos(adicionais).GetValueOrDefault(5) : null;
        var txId = referencia is null or "***" ? string.Empty : referencia;
        if (txId.Length > 30 || !txId.All(char.IsAsciiLetterOrDigit))
        {
            throw new ArgumentException("TXID do BR Code Pix inválido para o CNAB.", nameof(payload));
        }

        decimal? valorEstatico = null;
        if (estatico && campos.TryGetValue(54, out var valorQr))
        {
            if (!decimal.TryParse(valorQr, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var valor)
                || valor <= 0 || decimal.Round(valor, 2) != valor)
            {
                throw new ArgumentException("Valor do BR Code estático inválido.", nameof(payload));
            }

            valorEstatico = valor;
        }

        return new PixQrCode240(endereco, txId, valorEstatico);
    }

    private static Dictionary<int, string> LerCampos(string texto)
    {
        var campos = new Dictionary<int, string>();
        var restante = texto.AsSpan();
        while (!restante.IsEmpty)
        {
            if (restante.Length < 4 || !LerNumero(restante[..2], out var id)
                || !LerNumero(restante.Slice(2, 2), out var comprimento) || comprimento == 0
                || comprimento > restante.Length - 4 || !campos.TryAdd(id, restante.Slice(4, comprimento).ToString()))
            {
                throw new ArgumentException("Campo BR Code truncado, inválido ou duplicado.", nameof(texto));
            }

            restante = restante[(4 + comprimento)..];
        }

        return campos;
    }

    private static bool LerNumero(ReadOnlySpan<char> texto, out int valor) =>
        int.TryParse(texto, NumberStyles.None, CultureInfo.InvariantCulture, out valor);

    private static ushort CalcularCrc(string texto)
    {
        // CRC-16/CCITT-FALSE: inicial FFFF, polinômio 1021, sem reflexão nem XOR final.
        var crc = (ushort)0xffff;
        foreach (var b in Encoding.UTF8.GetBytes(texto))
        {
            crc ^= (ushort)(b << 8);
            for (var bit = 0; bit < 8; bit++)
            {
                crc = (ushort)((crc << 1) ^ ((crc & 0x8000) != 0 ? 0x1021 : 0));
            }
        }

        return crc;
    }
}
