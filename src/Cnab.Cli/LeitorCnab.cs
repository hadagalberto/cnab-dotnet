namespace Cnab.Cli;

using Cnab.Arquivo;

// Lê delimitadores CRLF, LF e CR sem alocar uma string do tamanho de uma linha inválida.
internal sealed class LeitorCnab : TextReader
{
    private const int LarguraMaxima = 400;
    private const int RegistrosMaximos = 999_999;
    private readonly StreamReader _leitor;
    private readonly char[] _buffer = new char[4096];
    private int _inicio;
    private int _fim;
    private int _numeroLinha;
    private string? _primeira;

    public LeitorCnab(string? caminho)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(caminho))
            {
                throw new ArgumentException("O caminho não pode ser vazio.", nameof(caminho));
            }

            _leitor = CnabEncoding.AbrirLeitor(caminho);
        }
        catch (Exception ex) when (ArquivoTexto.EhFalhaDeArquivo(ex))
        {
            throw new CliException($"Não foi possível ler '{caminho}': {ex.Message}");
        }
    }

    public string? EspiarPrimeira() => _primeira ??= LerLinha();

    public override string? ReadLine()
    {
        if (_primeira is not { } primeira)
        {
            return LerLinha();
        }

        _primeira = null;
        return primeira;
    }

    public IReadOnlyList<string> LerLinhas()
    {
        var linhas = new List<string>();
        while (ReadLine() is { } linha)
        {
            linhas.Add(linha);
        }

        return linhas;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _leitor.Dispose();
        }

        base.Dispose(disposing);
    }

    private string? LerLinha()
    {
        if (!CarregarBuffer())
        {
            return null;
        }

        if (++_numeroLinha > RegistrosMaximos)
        {
            throw new CliException($"O arquivo excede o máximo de {RegistrosMaximos} registros CNAB.");
        }

        Span<char> linha = stackalloc char[LarguraMaxima];
        var comprimento = 0;
        do
        {
            var trecho = _buffer.AsSpan(_inicio, _fim - _inicio);
            var delimitador = trecho.IndexOfAny('\r', '\n');
            var dados = delimitador < 0 ? trecho : trecho[..delimitador];
            if (dados.Length > LarguraMaxima - comprimento)
            {
                throw new CliException($"Comprimento inválido na linha {_numeroLinha}: mais de {LarguraMaxima} posições.");
            }

            dados.CopyTo(linha[comprimento..]);
            comprimento += dados.Length;
            _inicio += dados.Length;
            if (delimitador >= 0)
            {
                if (_buffer[_inicio++] == '\r' && CarregarBuffer() && _buffer[_inicio] == '\n')
                {
                    _inicio++;
                }

                break;
            }
        }
        while (CarregarBuffer());

        return new string(linha[..comprimento]);
    }

    private bool CarregarBuffer()
    {
        if (_inicio == _fim)
        {
            _inicio = 0;
            _fim = _leitor.Read(_buffer.AsSpan());
        }

        return _inicio < _fim;
    }
}
