namespace Cnab.Layouts.Cnab240;

using System.Globalization;
using Cnab.Arquivo;
using Cnab.Layouts.Cnab240.Registros;
using Cnab.Modelo;

/// <summary>Item de retorno: um par segmento T/U (cobrança) ou um segmento de pagamento.</summary>
public sealed record ItemRetorno240
{
    /// <summary>Inicializa um item.</summary>
    /// <param name="linhaOriginal">Linha exatamente como lida do arquivo.</param>
    public ItemRetorno240(string linhaOriginal)
    {
        LinhaOriginal = linhaOriginal;
    }

    /// <summary>Linha original do segmento principal (240 posições).</summary>
    public string LinhaOriginal { get; init; }

    /// <summary>Linha original do segmento U, quando pareado com um T.</summary>
    public string? LinhaValores { get; init; }

    /// <summary>
    /// Segmento T, quando presente. No layout próprio do Santander (H7815) os
    /// campos são lidos de <see cref="TituloSantander"/> e projetados aqui com
    /// o mesmo significado (nosso número, vencimento, valor, tarifa, motivos).
    /// </summary>
    public SegmentoT240? Titulo { get; init; }

    /// <summary>Segmento T no layout próprio do Santander (H7815), quando for o caso.</summary>
    public SegmentoTSantander240? TituloSantander { get; init; }

    /// <summary>
    /// Segmento T no layout do Itaú (carteira 38-40, nosso número 41-48, DAC
    /// 49, código de liquidação 222-223), quando o banco for 341.
    /// </summary>
    public SegmentoTItau240? TituloItau { get; init; }

    /// <summary>Segmento U, quando presente.</summary>
    public SegmentoU240? Valores { get; init; }

    /// <summary>Ocorrência principal (C044, posições 16-17 do T ou U).</summary>
    public OcorrenciaRetorno? Ocorrencia { get; init; }

    /// <summary>Motivos/rejeições (C047, posições 214-223 do T).</summary>
    public IReadOnlyList<OcorrenciaRetorno> Motivos { get; init; } = [];

    /// <summary>Ocorrências do pagador (A001, posições 154-157 do U).</summary>
    public IReadOnlyList<string> OcorrenciasPagador { get; init; } = [];

    /// <summary>
    /// Ocorrências de retorno de pagamentos (posições 231-240 dos segmentos
    /// A/B/J/O). No Inter, esta é a tabela G059 própria do banco.
    /// </summary>
    public IReadOnlyList<OcorrenciaRetorno> OcorrenciasPagamento { get; init; } = [];

    /// <summary>
    /// Pagamento tipado (segmentos A, J ou O de um lote de pagamentos), com a
    /// autenticação do segmento Z que vier depois dele. O segmento Z continua
    /// como item próprio, para preservar a ordem das linhas.
    /// </summary>
    public PagamentoRetorno240? Pagamento { get; init; }
}

/// <summary>Lote de retorno com seus itens e trailers.</summary>
public sealed record LoteRetorno240
{
    /// <summary>Linha original do header de lote, preservada para round-trip byte-exato.</summary>
    public string? LinhaHeader { get; init; }

    /// <summary>Linha original do trailer de lote, preservada para round-trip byte-exato.</summary>
    public string? LinhaTrailer { get; init; }

    /// <summary>Header de lote de cobrança (quando o lote é de cobrança).</summary>
    public HeaderLoteCobranca240? HeaderCobranca { get; init; }

    /// <summary>Header de lote de pagamentos (quando o lote é de pagamentos).</summary>
    public HeaderLotePagamento240? HeaderPagamento { get; init; }

    /// <summary>Itens de detalhe do lote.</summary>
    public IList<ItemRetorno240> Itens { get; init; } = new List<ItemRetorno240>();

    /// <summary>Trailer de lote de cobrança.</summary>
    public TrailerLoteCobranca240? TrailerCobranca { get; set; }

    /// <summary>Trailer de lote de pagamentos.</summary>
    public TrailerLotePagamento240? TrailerPagamento { get; set; }
}

/// <summary>Arquivo retorno CNAB 240 parseado.</summary>
public sealed record Retorno240
{
    /// <summary>Banco emissor (lido das posições 1-3).</summary>
    public required Banco Banco { get; init; }

    /// <summary>Header de arquivo.</summary>
    public required HeaderArquivo240 HeaderArquivo { get; init; }

    /// <summary>Linha original do header de arquivo, preservada para round-trip byte-exato.</summary>
    public string? LinhaHeaderArquivo { get; init; }

    /// <summary>Linha original do trailer de arquivo, preservada para round-trip byte-exato.</summary>
    public string? LinhaTrailerArquivo { get; init; }

    /// <summary>Lotes do arquivo.</summary>
    public required IReadOnlyList<LoteRetorno240> Lotes { get; init; }

    /// <summary>Trailer de arquivo.</summary>
    public required TrailerArquivo240 TrailerArquivo { get; init; }

    /// <summary>Perfil do banco usado na leitura.</summary>
    public required PerfilBanco240 Perfil { get; init; }

    /// <summary>
    /// <see langword="true"/> quando o arquivo segue o layout próprio de
    /// cobrança do Santander (H7815), e não o FEBRABAN puro (H7817).
    /// </summary>
    public bool LayoutSantanderH7815 { get; init; }
}

/// <summary>
/// Lê arquivos retorno CNAB 240 (registros T/U de cobrança e segmentos de
/// pagamento), validando comprimento de linha e mapeando os códigos de
/// ocorrência para <see cref="OcorrenciaRetorno"/> com descrição e família.
/// </summary>
public static class LeitorRetorno240
{
    /// <summary>Parseia o conteúdo completo de um arquivo retorno.</summary>
    /// <param name="conteudo">Conteúdo textual do arquivo (CRLF ou LF).</param>
    /// <param name="banco">Banco esperado; quando informado, confere o header.</param>
    /// <returns>Arquivo parseado.</returns>
    /// <exception cref="CampoCnabException">Linha inválida ou campo inconsistente.</exception>
    public static Retorno240 Ler(string conteudo, Banco? banco = null)
    {
        ArgumentNullException.ThrowIfNull(conteudo);
        var leitura = new Leitura(banco, manterItens: true);
        var linhas = LinhasCnab.Separar(conteudo);
        for (var i = 0; i < linhas.Count; i++)
        {
            leitura.Processar(linhas[i], i + 1);
        }

        return leitura.Concluir(linhas.Count);
    }

    /// <summary>
    /// Parseia um arquivo retorno lido de um <see cref="TextReader"/> (CRLF,
    /// LF ou CR), sem montar o arquivo inteiro numa string. Para arquivos em
    /// disco use <see cref="CnabEncoding.AbrirLeitor(string)"/>, que lê em
    /// Latin-1. Para não manter todos os itens em memória, use
    /// <see cref="LerItens(TextReader, Banco?)"/>.
    /// </summary>
    /// <param name="leitor">Leitor do arquivo; não é fechado.</param>
    /// <param name="banco">Banco esperado; quando informado, confere o header.</param>
    /// <returns>Arquivo parseado.</returns>
    /// <exception cref="CampoCnabException">Linha inválida ou campo inconsistente.</exception>
    public static Retorno240 Ler(TextReader leitor, Banco? banco = null)
    {
        ArgumentNullException.ThrowIfNull(leitor);
        var leitura = new Leitura(banco, manterItens: true);
        var numeroLinha = 0;
        while (leitor.ReadLine() is { } linha)
        {
            leitura.Processar(linha, ++numeroLinha);
        }

        return leitura.Concluir(numeroLinha);
    }

    /// <summary>
    /// Lê os itens um a um, sem guardar os já devolvidos. Um item é devolvido
    /// quando o próximo item principal (segmento T, A, J ou O) começa ou o lote
    /// fecha, porque o U completa o T anterior e o Z completa o pagamento
    /// anterior. Header, lotes e trailers são validados com as mesmas regras
    /// de <see cref="Ler(string, Banco?)"/>; um erro aparece quando a linha
    /// com problema é alcançada.
    /// </summary>
    /// <param name="leitor">Leitor do arquivo; não é fechado.</param>
    /// <param name="banco">Banco esperado; quando informado, confere o header.</param>
    /// <returns>Itens na ordem do arquivo, de todos os lotes.</returns>
    public static IEnumerable<ItemRetorno240> LerItens(TextReader leitor, Banco? banco = null)
    {
        ArgumentNullException.ThrowIfNull(leitor);
        return Iterar(leitor, banco);
    }

    private static IEnumerable<ItemRetorno240> Iterar(TextReader leitor, Banco? banco)
    {
        var leitura = new Leitura(banco, manterItens: false);
        var numeroLinha = 0;
        while (leitor.ReadLine() is { } linha)
        {
            leitura.Processar(linha, ++numeroLinha);
            while (leitura.Prontos.Count > 0)
            {
                yield return leitura.Prontos.Dequeue();
            }
        }

        _ = leitura.Concluir(numeroLinha);
        while (leitura.Prontos.Count > 0)
        {
            yield return leitura.Prontos.Dequeue();
        }
    }

    /// <summary>Estado da leitura linha a linha, comum a <c>Ler</c> e <c>LerItens</c>.</summary>
    private sealed class Leitura(Banco? bancoEsperado, bool manterItens)
    {
        private readonly List<LoteRetorno240> _lotes = [];
        private Banco? _emissor;
        private HeaderArquivo240? _header;
        private string? _linhaHeader;
        private PerfilBanco240? _perfil;
        private bool _h7815;
        private LoteRetorno240? _loteAtual;
        private int _linhaInicioLote;
        private bool _haPrincipalPendente;
        private int _ultimoPagamento = -1;
        private TrailerArquivo240? _trailer;
        private string? _linhaTrailer;

        /// <summary>Itens que já não podem mudar (só usado quando os itens não são mantidos).</summary>
        public Queue<ItemRetorno240> Prontos { get; } = new();

        public void Processar(string linha, int numeroLinha)
        {
            if (_header is null)
            {
                LerHeader(linha);
                return;
            }

            if (_trailer is not null)
            {
                throw new CampoCnabException("Registro após o trailer de arquivo.", "Tipo de Registro", numeroLinha, 8, 1);
            }

            var tipo = Tipo(linha, numeroLinha);
            if (!linha.AsSpan(0, 3).SequenceEqual(_linhaHeader.AsSpan(0, 3)))
            {
                throw new CampoCnabException("Banco difere do header de arquivo.", "Código do Banco", numeroLinha, 1, 3);
            }

            switch (tipo)
            {
                case Codigos240.HeaderLote:
                    ExigirLoteFechado(numeroLinha);
                    _loteAtual = NovoLote(linha, numeroLinha, _perfil!, _h7815) with { LinhaHeader = linha };
                    _linhaInicioLote = numeroLinha;
                    _ultimoPagamento = -1;
                    _haPrincipalPendente = false;
                    break;
                case Codigos240.Detalhe:
                    ConferirLote(linha, numeroLinha);
                    AdicionarDetalhe(_loteAtual!, linha, numeroLinha, _emissor!, _h7815, _ultimoPagamento);
                    AtualizarItensPendentes();
                    break;
                case Codigos240.TrailerLote:
                    ConferirLote(linha, numeroLinha);
                    FecharLote(_loteAtual!, linha, numeroLinha);
                    if (manterItens)
                    {
                        _lotes.Add(_loteAtual! with { LinhaTrailer = linha });
                    }
                    else
                    {
                        LiberarTodos();
                    }

                    _loteAtual = null;
                    break;
                case Codigos240.TrailerArquivo:
                    ExigirLoteFechado(numeroLinha);
                    _trailer = RegistroCnab<TrailerArquivo240>.Ler(linha, numeroLinha);
                    _linhaTrailer = linha;
                    break;
                default:
                    throw new CampoCnabException(
                        $"Tipo de registro {tipo} não esperado no retorno.", "Tipo de Registro", numeroLinha, 8, 1);
            }
        }

        public Retorno240 Concluir(int quantidadeLinhas)
        {
            if (quantidadeLinhas < 3)
            {
                throw new CampoCnabException("Arquivo retorno incompleto: esperado header, lote e trailer.");
            }

            if (_trailer is null)
            {
                throw new CampoCnabException("Arquivo retorno sem trailer de arquivo (tipo 9).");
            }

            return new Retorno240
            {
                Banco = _emissor!,
                HeaderArquivo = _header!,
                LinhaHeaderArquivo = _linhaHeader,
                Lotes = _lotes,
                TrailerArquivo = _trailer,
                LinhaTrailerArquivo = _linhaTrailer,
                Perfil = _perfil!,
                LayoutSantanderH7815 = _h7815,
            };
        }

        private void LerHeader(string linha)
        {
            _h7815 = EhSantanderH7815(linha);
            var header = _h7815
                ? ProjetarHeaderArquivo(RegistroCnab<HeaderArquivoRetornoSantander240>.Ler(linha, 1))
                : RegistroCnab<HeaderArquivo240>.Ler(linha, 1);
            if (header.TipoRegistro != Codigos240.HeaderArquivo)
            {
                throw new CampoCnabException(
                    "Primeira linha não é header de arquivo (tipo 0).", "Tipo de Registro", 1, 8, 1);
            }

            if (header.CodigoRemessaRetorno != Codigos240.Retorno)
            {
                throw new CampoCnabException("Esperado código 2 de retorno.", "Código Remessa/Retorno", 1, 143, 1);
            }

            var emissor = bancoEsperado ?? Bancos.Obter(header.Banco);
            if (header.Banco != emissor.Codigo)
            {
                throw new CampoCnabException(
                    $"Banco do header ({header.Banco:000}) difere do esperado ({emissor.Codigo:000}).",
                    "Código do Banco", 1, 1, 3);
            }

            _header = header;
            _linhaHeader = linha;
            _emissor = emissor;
            _perfil = PerfilBanco240.Obter(emissor);
        }

        private void ExigirLoteFechado(int numeroLinha)
        {
            if (_loteAtual is not null)
            {
                throw new CampoCnabException("Lote anterior sem trailer de lote.", "Tipo de Registro", numeroLinha, 8, 1);
            }
        }

        private void ConferirLote(string linha, int numeroLinha)
        {
            if (_loteAtual is null || !linha.AsSpan(3, 4).SequenceEqual(_loteAtual.LinhaHeader.AsSpan(3, 4)))
            {
                throw new CampoCnabException("Registro fora do seu lote.", "Lote de Serviço", numeroLinha, 4, 4);
            }

            var registrosPermitidos = linha[7] == '3' ? 99_999 : 100_000;
            if (numeroLinha - _linhaInicioLote > registrosPermitidos)
            {
                throw new CampoCnabException("Lote excede 99.999 registros de detalhe (G038).", "Lote de Serviço", numeroLinha, 4, 4);
            }
        }

        // Um item só pode mudar enquanto for o último item principal do lote
        // (o U completa o T; o Z completa o último pagamento). Tudo antes do
        // último item principal está pronto.
        private void AtualizarItensPendentes()
        {
            var itens = (List<ItemRetorno240>)_loteAtual!.Itens;
            var ultimo = itens[^1];
            if (ultimo.Pagamento is not null)
            {
                _ultimoPagamento = itens.Count - 1;
            }

            if (manterItens)
            {
                return;
            }

            if (ultimo.Titulo is not null || ultimo.Pagamento is not null)
            {
                var quantidade = itens.Count - 1;
                for (var i = 0; i < quantidade; i++)
                {
                    Prontos.Enqueue(itens[i]);
                }

                itens.RemoveRange(0, quantidade);
                _haPrincipalPendente = true;
                _ultimoPagamento = ultimo.Pagamento is null ? -1 : 0;
            }
            else if (!_haPrincipalPendente)
            {
                LiberarTodos();
            }
        }

        private void LiberarTodos()
        {
            if (manterItens || _loteAtual is null)
            {
                return;
            }

            foreach (var item in _loteAtual.Itens)
            {
                Prontos.Enqueue(item);
            }

            _loteAtual.Itens.Clear();
        }
    }

    /// <summary>
    /// O Santander publica dois layouts de cobrança CNAB 240: o próprio
    /// (H7815) e o FEBRABAN puro (H7817). No header de arquivo do H7815 a
    /// posição 17 é o tipo de inscrição (1/2) após 8 brancos (9-16); no
    /// FEBRABAN, 9-17 são brancos e o tipo de inscrição está na posição 18.
    /// </summary>
    internal static bool EhSantanderH7815(string header) =>
        header.Length == Codigos240.TamanhoRegistro
            && header.StartsWith("033", StringComparison.Ordinal)
            && header[16] is '1' or '2'
            && string.IsNullOrWhiteSpace(header.Substring(8, 8));

    private static HeaderArquivo240 ProjetarHeaderArquivo(HeaderArquivoRetornoSantander240 h) => new()
    {
        Banco = h.Banco,
        Lote = h.Lote,
        TipoRegistro = h.TipoRegistro,
        TipoInscricaoEmpresa = h.TipoInscricaoEmpresa,
        NumeroInscricaoEmpresa = h.NumeroInscricaoEmpresa,
        Convenio = h.CodigoBeneficiario,
        Agencia = h.Agencia,
        DvAgencia = h.DvAgencia,
        Conta = h.Conta,
        DvConta = h.DvConta,
        NomeEmpresa = h.NomeEmpresa,
        NomeBanco = h.NomeBanco,
        CodigoRemessaRetorno = h.CodigoRemessaRetorno,
        DataGeracao = h.DataGeracao,
        NumeroSequencialArquivo = h.NumeroSequencialArquivo,
        VersaoLayout = h.VersaoLayout,
    };

    private static HeaderLoteCobranca240 ProjetarHeaderLote(HeaderLoteRetornoSantander240 h) => new()
    {
        Banco = h.Banco,
        Lote = h.Lote,
        TipoRegistro = h.TipoRegistro,
        TipoOperacao = h.TipoOperacao,
        TipoServico = h.TipoServico,
        VersaoLayoutLote = h.VersaoLayoutLote,
        TipoInscricaoEmpresa = h.TipoInscricaoEmpresa,
        NumeroInscricaoEmpresa = h.NumeroInscricaoEmpresa,
        Convenio = h.CodigoBeneficiario,
        Agencia = h.Agencia,
        DvAgencia = h.DvAgencia,
        Conta = h.Conta,
        DvConta = h.DvConta,
        NomeEmpresa = h.NomeEmpresa,
        NumeroRemessaRetorno = h.NumeroRetorno,
        DataGravacao = h.DataGravacao,
    };

    private static SegmentoT240 ProjetarSegmentoT(SegmentoTItau240 t) => new()
    {
        Banco = t.Banco,
        Lote = t.Lote,
        TipoRegistro = t.TipoRegistro,
        Sequencial = t.Sequencial,
        Segmento = t.Segmento,
        CodigoMovimento = t.CodigoMovimento,
        Agencia = t.Agencia,
        Conta = t.Conta,
        DvAgenciaConta = t.DacAgenciaConta,
        NossoNumero = t.NossoNumero,
        Carteira = t.Carteira,
        NumeroDocumento = t.SeuNumero,
        DataVencimento = t.DataVencimento,
        Valor = t.Valor,
        AgenciaCobradora = t.AgenciaCobradora,
        DvAgenciaCobradora = t.DvAgenciaCobradora,
        IdentificacaoTituloEmpresa = t.IdentificacaoTituloEmpresa,
        TipoInscricaoPagador = t.TipoInscricaoPagador,
        NumeroInscricaoPagador = t.NumeroInscricaoPagador,
        NomePagador = t.NomePagador,
        ValorTarifa = t.ValorTarifa,
        MotivoOcorrencia = t.Erros,
    };

    private static SegmentoT240 ProjetarSegmentoT(SegmentoTCaixa240 t) => new()
    {
        NossoNumero = t.ModalidadeSinco == 9 ? "9" + t.NossoNumero : t.NossoNumero,
        Conta = long.TryParse(t.CodigoBeneficiario, NumberStyles.None, CultureInfo.InvariantCulture, out var conta) ? conta : 0,
        NumeroInscricaoPagador = t.NumeroInscricaoPagador,
        Banco = t.Banco,
        Lote = t.Lote,
        TipoRegistro = t.TipoRegistro,
        Sequencial = t.Sequencial,
        Segmento = t.Segmento,
        CodigoMovimento = t.CodigoMovimento,
        Carteira = t.Carteira,
        NumeroDocumento = t.NumeroDocumento,
        DataVencimento = t.DataVencimento,
        Valor = t.Valor,
        BancoCobrador = t.BancoCobrador,
        AgenciaCobradora = t.AgenciaCobradora,
        DvAgenciaCobradora = t.DvAgenciaCobradora,
        IdentificacaoTituloEmpresa = t.IdentificacaoTituloEmpresa,
        CodigoMoeda = t.CodigoMoeda,
        TipoInscricaoPagador = t.TipoInscricaoPagador,
        NomePagador = t.NomePagador,
        ValorTarifa = t.ValorTarifa,
        MotivoOcorrencia = t.MotivoOcorrencia,
    };

    private static SegmentoT240 ProjetarSegmentoT(SegmentoTSantander240 t) => new()
    {
        Banco = t.Banco,
        Lote = t.Lote,
        TipoRegistro = t.TipoRegistro,
        Sequencial = t.Sequencial,
        Segmento = t.Segmento,
        CodigoMovimento = t.CodigoMovimento,
        Agencia = t.Agencia,
        DvAgencia = t.DvAgencia,
        Conta = t.Conta,
        DvConta = t.DvConta,
        NossoNumero = t.NossoNumero,
        Carteira = t.Carteira.Length == 1 && char.IsAsciiDigit(t.Carteira[0]) ? t.Carteira[0] - '0' : 0,
        NumeroDocumento = t.SeuNumero,
        DataVencimento = t.DataVencimento,
        Valor = t.Valor,
        BancoCobrador = t.BancoCobrador,
        AgenciaCobradora = t.AgenciaCobradora,
        DvAgenciaCobradora = t.DvAgenciaCobradora,
        IdentificacaoTituloEmpresa = t.IdentificacaoTituloEmpresa,
        CodigoMoeda = t.CodigoMoeda,
        TipoInscricaoPagador = t.TipoInscricaoPagador,
        NumeroInscricaoPagador = t.NumeroInscricaoPagador,
        NomePagador = t.NomePagador,
        ValorTarifa = t.ValorTarifa,
        MotivoOcorrencia = t.MotivoOcorrencia,
    };

    /// <summary>
    /// Devolve as linhas do retorno exatamente como foram lidas. Os registros
    /// tipados servem para interpretação (ocorrências, valores, datas); usá-los
    /// para reconstruir o arquivo apagaria diferenças reais do emissor —
    /// maiúsculas/minúsculas em nomes e campos numéricos em branco, por
    /// exemplo — e tornaria o round-trip circular. Quando o objeto foi
    /// montado à mão (sem linha original), o registro tipado é usado como
    /// fallback.
    /// </summary>
    /// <param name="retorno">Retorno parseado.</param>
    /// <returns>Linhas sem delimitadores, byte-idênticas às lidas.</returns>
    public static IReadOnlyList<string> EscreverLinhas(Retorno240 retorno)
    {
        ArgumentNullException.ThrowIfNull(retorno);
        var linhas = new List<string>
        {
            retorno.LinhaHeaderArquivo ?? RegistroCnab<HeaderArquivo240>.Escrever(retorno.HeaderArquivo),
        };
        foreach (var lote in retorno.Lotes)
        {
            linhas.Add(lote.LinhaHeader ?? (lote.HeaderCobranca is not null
                ? RegistroCnab<HeaderLoteCobranca240>.Escrever(lote.HeaderCobranca)
                : lote.HeaderPagamento is not null
                    ? RegistroCnab<HeaderLotePagamento240>.Escrever(lote.HeaderPagamento)
                    : string.Empty));

            foreach (var item in lote.Itens)
            {
                // LinhaOriginal e LinhaValores guardam o texto lido, sem
                // normalização de caixa nem preenchimento de numéricos.
                linhas.Add(item.LinhaOriginal);
                if (item.LinhaValores is not null)
                {
                    linhas.Add(item.LinhaValores);
                }
            }

            linhas.Add(lote.LinhaTrailer ?? (lote.TrailerCobranca is not null
                ? RegistroCnab<TrailerLoteCobranca240>.Escrever(lote.TrailerCobranca)
                : lote.TrailerPagamento is not null
                    ? RegistroCnab<TrailerLotePagamento240>.Escrever(lote.TrailerPagamento)
                    : string.Empty));
        }

        linhas.Add(retorno.LinhaTrailerArquivo ?? RegistroCnab<TrailerArquivo240>.Escrever(retorno.TrailerArquivo));
        return linhas;
    }

    private static int Tipo(string linha, int numeroLinha)
    {
        if (linha.Length != Codigos240.TamanhoRegistro)
        {
            throw new TamanhoRegistroException(
                "Linha de retorno com tamanho incorreto", Codigos240.TamanhoRegistro, linha.Length, numeroLinha);
        }

        var texto = linha.Substring(7, 1);
        return int.TryParse(texto, NumberStyles.None, CultureInfo.InvariantCulture, out var tipo)
            ? tipo
            : throw new CampoCnabException("Tipo de registro não numérico", "Tipo de Registro", numeroLinha, 8, 1);
    }

    private static LoteRetorno240 NovoLote(string linha, int numeroLinha, PerfilBanco240 perfil, bool h7815)
    {
        if (h7815)
        {
            return new LoteRetorno240
            {
                HeaderCobranca = ProjetarHeaderLote(RegistroCnab<HeaderLoteRetornoSantander240>.Ler(linha, numeroLinha)),
            };
        }

        var operacao = linha.Substring(8, 1);
        var servico = linha.Substring(9, 2);
        if (operacao == perfil.OperacaoCobrancaRetorno.ToString()
            || servico == Codigos240.ServicoCobranca)
        {
            return new LoteRetorno240
            {
                HeaderCobranca = RegistroCnab<HeaderLoteCobranca240>.Ler(linha, numeroLinha),
            };
        }

        return new LoteRetorno240
        {
            HeaderPagamento = RegistroCnab<HeaderLotePagamento240>.Ler(linha, numeroLinha),
        };
    }

    private static void AdicionarDetalhe(
        LoteRetorno240 lote, string linha, int numeroLinha, Banco banco, bool h7815, int ultimoPagamento)
    {
        var segmento = linha.Substring(13, 1);
        if (segmento == Codigos240.SegmentoT.ToString())
        {
            var santander = h7815 ? RegistroCnab<SegmentoTSantander240>.Ler(linha, numeroLinha) : null;
            var itau = banco.Codigo == Bancos.Itau.Codigo
                ? RegistroCnab<SegmentoTItau240>.Ler(linha, numeroLinha)
                : null;
            var titulo = santander is not null ? ProjetarSegmentoT(santander)
                : itau is not null ? ProjetarSegmentoT(itau)
                : banco.Codigo == 104 ? ProjetarSegmentoT(RegistroCnab<SegmentoTCaixa240>.Ler(linha, numeroLinha))
                : RegistroCnab<SegmentoT240>.Ler(linha, numeroLinha);
            var codigo = titulo.CodigoMovimento.ToString("00", CultureInfo.InvariantCulture);
            lote.Itens.Add(new ItemRetorno240(linha)
            {
                Titulo = titulo,
                TituloSantander = santander,
                TituloItau = itau,
                Ocorrencia = TabelasOcorrencias.Obter(banco, codigo),
                Motivos = InterpretarMotivos(titulo.MotivoOcorrencia, banco),
            });
            return;
        }

        if (segmento == Codigos240.SegmentoU.ToString())
        {
            var valores = RegistroCnab<SegmentoU240>.Ler(linha, numeroLinha);
            var codigo = valores.CodigoMovimento.ToString("00", CultureInfo.InvariantCulture);
            var itemAnterior = lote.Itens.Count > 0 ? lote.Itens[^1] : null;
            if (itemAnterior is not null && itemAnterior.Titulo is not null && itemAnterior.Valores is null)
            {
                lote.Itens.RemoveAt(lote.Itens.Count - 1);
                lote.Itens.Add(itemAnterior with
                {
                    LinhaValores = linha,
                    Valores = valores,
                    OcorrenciasPagador = InterpretarOcorrenciasPagador(valores.CodigoOcorrenciaPagador),
                });
                return;
            }

            lote.Itens.Add(new ItemRetorno240(linha)
            {
                Valores = valores,
                Ocorrencia = TabelasOcorrencias.Obter(banco, codigo),
                OcorrenciasPagador = InterpretarOcorrenciasPagador(valores.CodigoOcorrenciaPagador),
            });
            return;
        }

        var pixJ52 = lote.HeaderPagamento?.FormaLancamento == 47 && segmento == "J" && linha.AsSpan(17, 2).SequenceEqual("52");
        var ocorrencias = pixJ52 ? [] : InterpretarOcorrenciasPagamento(linha, banco, lote.HeaderPagamento is not null);
        PagamentoRetorno240? pagamento = null;
        if (lote.HeaderPagamento is not null)
        {
            if (segmento == "Z")
            {
                AnexarAutenticacao(lote, ultimoPagamento, RegistroCnab<SegmentoZ240>.Ler(linha, numeroLinha));
            }
            else
            {
                pagamento = LerPagamento(segmento, linha, numeroLinha, ocorrencias);
            }
        }

        lote.Itens.Add(new ItemRetorno240(linha)
        {
            OcorrenciasPagamento = ocorrencias,
            Pagamento = pagamento,
        });
    }

    private static PagamentoRetorno240? LerPagamento(
        string segmento, string linha, int numeroLinha, IReadOnlyList<OcorrenciaRetorno> ocorrencias)
    {
        // G059: "00" = crédito ou débito efetivado ("indica que o pagamento
        // foi confirmado").
        var efetivado = ocorrencias.Any(static o => o.Codigo == "00");
        switch (segmento)
        {
            case "A":
                {
                    var a = RegistroCnab<SegmentoARetorno240>.Ler(linha, numeroLinha);
                    return new PagamentoRetorno240
                    {
                        Tipo = TipoPagamentoRetorno240.Credito,
                        SeuNumero = a.SeuNumero,
                        NossoNumero = a.NossoNumero,
                        Favorecido = a.NomeFavorecido,
                        ValorPrevisto = a.ValorPagamento,
                        ValorReal = a.ValorRealEfetivacao,
                        DataPrevista = a.DataPagamento,
                        DataEfetivacao = a.DataRealEfetivacao,
                        Efetivado = efetivado,
                        Ocorrencias = ocorrencias,
                        SegmentoA = a,
                    };
                }

            // O J-52 (registro opcional do J) traz "52" em 18-19 (G067), onde o
            // J traz o código de barras; não descreve um pagamento.
            case "J" when linha.Substring(17, 2) != Codigos240.IdentificadorJ52.ToString(CultureInfo.InvariantCulture):
                {
                    var j = RegistroCnab<SegmentoJRetorno240>.Ler(linha, numeroLinha);
                    return new PagamentoRetorno240
                    {
                        Tipo = TipoPagamentoRetorno240.Titulo,
                        SeuNumero = j.SeuNumero,
                        NossoNumero = j.NossoNumero,
                        Favorecido = j.NomeBeneficiario,
                        ValorPrevisto = j.ValorPagamento,
                        ValorReal = efetivado ? j.ValorPagamento : null,
                        DataPrevista = j.DataPagamento,
                        DataEfetivacao = efetivado ? j.DataPagamento : null,
                        Efetivado = efetivado,
                        Ocorrencias = ocorrencias,
                        SegmentoJ = j,
                    };
                }

            case "O":
                {
                    var o = RegistroCnab<SegmentoORetorno240>.Ler(linha, numeroLinha);
                    return new PagamentoRetorno240
                    {
                        Tipo = TipoPagamentoRetorno240.Tributo,
                        SeuNumero = o.SeuNumero,
                        NossoNumero = o.NossoNumero,
                        Favorecido = o.NomeConcessionaria,
                        ValorPrevisto = o.ValorPagamento,
                        ValorReal = efetivado ? o.ValorPagamento : null,
                        DataPrevista = o.DataPagamento,
                        DataEfetivacao = efetivado ? o.DataPagamento : null,
                        Efetivado = efetivado,
                        Ocorrencias = ocorrencias,
                        SegmentoO = o,
                    };
                }

            default:
                return null;
        }
    }

    // O segmento Z é "único por pagamento" e vem depois dos segmentos do
    // pagamento a que se refere (A/B, J/J-52 ou O).
    private static void AnexarAutenticacao(LoteRetorno240 lote, int indicePagamento, SegmentoZ240 z)
    {
        if (indicePagamento < 0)
        {
            return;
        }

        var item = lote.Itens[indicePagamento];
        if (item.Pagamento is { SegmentoZ: null } pagamento)
        {
            lote.Itens[indicePagamento] = item with
            {
                Pagamento = pagamento with
                {
                    Autenticacao = z.AutenticacaoBancaria,
                    AutenticacaoLegislacao = z.AutenticacaoLegislacao,
                    SegmentoZ = z,
                },
            };
        }
    }

    private static IReadOnlyList<OcorrenciaRetorno> InterpretarOcorrenciasPagamento(
        string linha, Banco banco, bool lotePagamento)
    {
        if (linha.Length < 240)
        {
            return [];
        }

        var codigos = linha.Substring(230, 10);
        var ocorrencias = new List<OcorrenciaRetorno>();
        for (var i = 0; i + 1 < codigos.Length; i += 2)
        {
            // G059: "00" = crédito ou débito efetivado, o código que confirma o
            // pagamento. Só vale na primeira posição de um lote de pagamentos;
            // "00" depois de outro código é preenchimento das posições não usadas.
            var codigo = codigos.Substring(i, 2).Trim();
            if (codigo.Length == 0 || (codigo == "00" && (i > 0 || !lotePagamento)) || !codigo.All(char.IsLetterOrDigit))
            {
                continue;
            }

            try
            {
                ocorrencias.Add(TabelasOcorrencias.ObterPagamento(banco, codigo));
            }
            catch (ArgumentException)
            {
                // Código não publicado nas fontes consultadas: não inventar.
            }
        }

        return ocorrencias;
    }

    private static void FecharLote(LoteRetorno240 lote, string linha, int numeroLinha)
    {
        if (lote.HeaderCobranca is not null)
        {
            lote.TrailerCobranca = RegistroCnab<TrailerLoteCobranca240>.Ler(linha, numeroLinha);
        }
        else
        {
            lote.TrailerPagamento = RegistroCnab<TrailerLotePagamento240>.Ler(linha, numeroLinha);
        }
    }

    private static IReadOnlyList<OcorrenciaRetorno> InterpretarMotivos(string conteudo, Banco banco)
    {
        var motivos = new List<OcorrenciaRetorno>();
        for (var i = 0; i + 1 < conteudo.Length; i += 2)
        {
            var codigo = conteudo.Substring(i, 2).Trim();
            if (codigo.Length == 0 || codigo == "00")
            {
                continue;
            }

            motivos.Add(new OcorrenciaRetorno(
                codigo,
                TabelasOcorrencias.ObterMotivo(banco, codigo),
                FamiliaOcorrencia.Rejeicao));
        }

        return motivos;
    }

    private static IReadOnlyList<string> InterpretarOcorrenciasPagador(string conteudo)
    {
        var codigo = conteudo.Trim();
        return codigo.Length == 0 || codigo == "0000" ? [] : [codigo];
    }
}
