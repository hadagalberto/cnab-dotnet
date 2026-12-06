namespace Cnab.Layouts.Cnab240;

using System.Globalization;
using Cnab.Arquivo;
using Cnab.Bancos;
using Cnab.Boleto;
using Cnab.Layouts.Cnab240.Registros;
using Cnab.Modelo;

/// <summary>Classe das carteiras de cobrança usadas no trailer de lote FEBRABAN.</summary>
public enum CarteiraCobranca240
{
    /// <summary>Cobrança simples.</summary>
    Simples,

    /// <summary>Cobrança vinculada.</summary>
    Vinculada,

    /// <summary>Cobrança caucionada.</summary>
    Caucionada,

    /// <summary>Cobrança descontada.</summary>
    Descontada,
}

/// <summary>
/// Opções de mapeamento entre o domínio e os campos FEBRABAN. Os mapas podem
/// ser ajustados para cobrir tabelas específicas de cada banco; os padrões
/// seguem os domínios publicados nos manuais citados em <c>docs/layouts.md</c>.
/// </summary>
public sealed record OpcoesGeracao240
{
    /// <summary>Código de movimento remessa padrão (C004): "01" = entrada de títulos.</summary>
    public int CodigoMovimentoRemessa { get; init; } = 1; // C004 "01" — entrada de títulos

    /// <summary>
    /// Código da espécie do título (posições 107-108 do segmento P) por tipo
    /// do domínio. <see langword="null"/> (padrão) usa a tabela do manual do
    /// banco: FEBRABAN V10.9 C015 para a maioria, a nota 11 do manual Itaú
    /// (jan/2017) para o 341 e a nota 20 do H7815 v6 para o Santander.
    /// </summary>
    public IReadOnlyDictionary<EspecieDocumento, int>? MapaEspecies { get; init; }

    /// <summary>Forma de lançamento (G029) por tipo de pagamento.</summary>
    public IReadOnlyDictionary<TipoPagamento, int> MapaFormaLancamento { get; init; } = MapaFormasPadrao;

    /// <summary>Câmara centralizadora (P001) por tipo de pagamento.</summary>
    public IReadOnlyDictionary<TipoPagamento, int> MapaCamara { get; init; } = MapaCamarasPadrao;

    /// <summary>
    /// Modalidade do nosso número SIGCB da CAIXA (posições 41-42 do segmento P):
    /// "14" = título registrado com emissão pelo beneficiário (padrão), "11" =
    /// emissão pela CAIXA. Manual SIGCB 67.118 v031, nota G069.
    /// </summary>
    public string ModalidadeCarteiraCaixa { get; init; } = "14";

    /// <summary>Classifica a carteira de um título para o trailer de lote de cobrança.</summary>
    public Func<Titulo, CarteiraCobranca240> ClassificarCarteira { get; init; } = static _ => CarteiraCobranca240.Simples;

    /// <summary>
    /// FEBRABAN V10.9, C015 (Espécie do Título). Plano de melhorias 2026-12,
    /// item 5: o mapa anterior gravava "01" (= CH, cheque) para duplicata
    /// mercantil por indicação; a verificação cruzada com a BoletoNetCore
    /// apontou a divergência.
    /// </summary>
    internal static IReadOnlyDictionary<EspecieDocumento, int> EspeciesFebraban { get; } =
        new Dictionary<EspecieDocumento, int>
        {
            [EspecieDocumento.DuplicataMercantilIndicacao] = 3, // DMI
            [EspecieDocumento.DuplicataServicoIndicacao] = 5, // DSI
            [EspecieDocumento.DuplicataRural] = 6, // DR
            [EspecieDocumento.LetraCambio] = 7, // LC
            [EspecieDocumento.NotaPromissoria] = 12, // NP
            [EspecieDocumento.NotaPromissoriaRural] = 13, // NPR
            [EspecieDocumento.NotaSeguros] = 16, // NS
            [EspecieDocumento.Recibo] = 17, // RC
            [EspecieDocumento.NotaDebito] = 19, // ND
            [EspecieDocumento.Outros] = 99,
        };

    /// <summary>
    /// Itaú, "Layout de Arquivos FEBRABAN 240" (jan/2017), nota 11: tabela
    /// própria. O Itaú não distingue duplicata "por indicação"; não há código
    /// para duplicata rural nem nota promissória rural.
    /// </summary>
    internal static IReadOnlyDictionary<EspecieDocumento, int> EspeciesItau { get; } =
        new Dictionary<EspecieDocumento, int>
        {
            [EspecieDocumento.DuplicataMercantilIndicacao] = 1, // duplicata mercantil
            [EspecieDocumento.NotaPromissoria] = 2,
            [EspecieDocumento.NotaSeguros] = 3,
            [EspecieDocumento.Recibo] = 5,
            [EspecieDocumento.DuplicataServicoIndicacao] = 8, // duplicata de serviço
            [EspecieDocumento.LetraCambio] = 9,
            [EspecieDocumento.NotaDebito] = 13,
            [EspecieDocumento.Outros] = 99, // diversos
        };

    /// <summary>
    /// Santander, H7815 v6 (fev/2023), nota 20: tabela própria. Letra de
    /// câmbio só existe para os bancos 353/008, e não há códigos para
    /// duplicata rural, nota de seguro, nota de débito nem "outros".
    /// </summary>
    internal static IReadOnlyDictionary<EspecieDocumento, int> EspeciesSantander { get; } =
        new Dictionary<EspecieDocumento, int>
        {
            [EspecieDocumento.DuplicataMercantilIndicacao] = 2, // DM
            [EspecieDocumento.DuplicataServicoIndicacao] = 4, // DS
            [EspecieDocumento.NotaPromissoria] = 12, // NP
            [EspecieDocumento.NotaPromissoriaRural] = 13, // NR
            [EspecieDocumento.Recibo] = 17, // RC
        };

    internal static int CodigoEspecie(Remessa240 remessa, EspecieDocumento especie)
    {
        var mapa = remessa.Opcoes.MapaEspecies ?? remessa.Banco.Codigo switch
        {
            341 => EspeciesItau,
            33 => EspeciesSantander,
            _ => EspeciesFebraban,
        };
        return mapa.TryGetValue(especie, out var codigo)
            ? codigo
            : throw new ArgumentException(
                $"A espécie {especie} não tem código na tabela do banco {remessa.Banco.Codigo:000}; "
                    + "informe o código em Opcoes.MapaEspecies.",
                nameof(remessa));
    }

    private static IReadOnlyDictionary<TipoPagamento, int> MapaFormasPadrao { get; } =
        new Dictionary<TipoPagamento, int>
        {
            [TipoPagamento.CreditoEmConta] = 1,
            [TipoPagamento.Doc] = 3,
            [TipoPagamento.Ted] = 41,
            [TipoPagamento.PixChave] = 45,
            [TipoPagamento.PixQrCode] = 47,
            [TipoPagamento.BoletoCodigoBarras] = 31,
            [TipoPagamento.TributoCodigoBarras] = 11,
        };

    private static IReadOnlyDictionary<TipoPagamento, int> MapaCamarasPadrao { get; } =
        new Dictionary<TipoPagamento, int>
        {
            [TipoPagamento.CreditoEmConta] = 0,
            [TipoPagamento.Doc] = 700,
            [TipoPagamento.Ted] = 18,
            [TipoPagamento.PixChave] = 9,
            [TipoPagamento.PixQrCode] = 9,
        };
}

/// <summary>
/// Arquivo de remessa CNAB 240: cabeçalho, lotes de cobrança e/ou pagamentos
/// e trailers com contadores e somatórias calculados automaticamente.
/// </summary>
public sealed record Remessa240
{
    /// <summary>Banco emissor do arquivo.</summary>
    public required Banco Banco { get; init; }

    /// <summary>Cedente/beneficiário (empresa).</summary>
    public required Cedente Cedente { get; init; }

    /// <summary>Número sequencial do arquivo (NSA), posições 158-163.</summary>
    public required int NumeroSequencialArquivo { get; init; }

    /// <summary>Data de geração do arquivo.</summary>
    public required DateOnly DataGeracao { get; init; }

    /// <summary>Hora de geração do arquivo.</summary>
    public required TimeOnly HoraGeracao { get; init; }

    /// <summary>Código do convênio no banco (quando aplicável ao banco).</summary>
    public string Convenio { get; init; } = string.Empty;

    /// <summary>
    /// Código do beneficiário da CAIXA (7 posições), usado no header de lote e
    /// no segmento P conforme o manual SIGCB 67.118 v031.
    /// </summary>
    public string CodigoBeneficiario { get; init; } = string.Empty;

    /// <summary>
    /// Código do produto do Bradesco (3 posições, identificação do título no
    /// banco no segmento P). Obrigatório para remessas de cobrança do Bradesco.
    /// </summary>
    public string CodigoProduto { get; init; } = string.Empty;

    /// <summary>
    /// Carteira de cobrança do convênio BB (2 dígitos, por exemplo "17"),
    /// obrigatória para cobrança no Banco do Brasil. Compõe o campo "código do
    /// convênio no banco" (header de arquivo 33-52 e header de lote 34-53) no
    /// formato "9999999990014CCVVV  " da publicação "Particularidades BB —
    /// Leiaute CNAB 240" (novembro/2026), campos 07.0/11.1 BB3.
    /// </summary>
    public string CarteiraBb { get; init; } = string.Empty;

    /// <summary>
    /// Variação da carteira de cobrança BB (3 dígitos, por exemplo "019"),
    /// obrigatória para cobrança no Banco do Brasil (campos 07.0/11.1 BB4).
    /// </summary>
    public string VariacaoCarteiraBb { get; init; } = string.Empty;

    /// <summary>
    /// Marca a remessa BB como arquivo de teste: grava "TS" nas posições 52-53
    /// do header de lote (campo 11.1 BB5). O convênio precisa estar em situação
    /// TESTE no banco; caso contrário, o arquivo é rejeitado.
    /// </summary>
    public bool RemessaTesteBb { get; init; }

    /// <summary>Número remessa/retorno do header de lote de cobrança; usa NSA quando ausente.</summary>
    public long? NumeroRemessaRetorno { get; init; }

    /// <summary>Perfil com as peculiaridades do banco; deduzido de <see cref="Banco"/> quando ausente.</summary>
    public PerfilBanco240? Perfil { get; init; }

    /// <summary>Lotes de cobrança (segmentos P/Q/R).</summary>
    public IReadOnlyList<LoteCobranca> LotesCobranca { get; init; } = [];

    /// <summary>Lotes de pagamento (segmentos A/B, J/J-52 ou O).</summary>
    public IReadOnlyList<LotePagamento> LotesPagamento { get; init; } = [];

    /// <summary>Opções de mapeamento domínio → campos.</summary>
    public OpcoesGeracao240 Opcoes { get; init; } = new();

    /// <summary>Opções de montagem do arquivo (CRLF/Latin-1 por padrão).</summary>
    public OpcoesArquivo OpcoesArquivo { get; init; } = OpcoesArquivo.Padrao;
}

/// <summary>
/// Gera arquivos de remessa CNAB 240 a partir do domínio, calculando NSR,
/// contadores e somatórias dos trailers. Nenhum campo é deixado como stub:
/// todos os segmentos declarados são efetivamente preenchidos.
/// </summary>
public static class GeradorRemessa240
{
    /// <summary>Gera o conteúdo completo do arquivo (com delimitadores de linha).</summary>
    /// <param name="remessa">Dados da remessa.</param>
    /// <returns>Conteúdo do arquivo.</returns>
    public static string Gerar(Remessa240 remessa) =>
        EscritorDeArquivo.Montar(GerarLinhas(remessa), remessa.OpcoesArquivo);

    /// <summary>
    /// Gera o arquivo direto num <see cref="TextWriter"/>, sem montar o
    /// conteúdo inteiro numa string. As linhas são validadas e geradas antes
    /// da primeira escrita, então um erro de validação não deixa arquivo pela
    /// metade. Para gravar em disco use
    /// <see cref="CnabEncoding.AbrirEscritor(string)"/> (Latin-1).
    /// </summary>
    /// <param name="remessa">Dados da remessa.</param>
    /// <param name="destino">Escritor de destino; não é fechado.</param>
    public static void Gerar(Remessa240 remessa, TextWriter destino)
    {
        ArgumentNullException.ThrowIfNull(remessa);
        ArgumentNullException.ThrowIfNull(destino);
        EscritorDeArquivo.Escrever(GerarLinhas(remessa), destino, remessa.OpcoesArquivo);
    }

    /// <summary>Gera as linhas de 240 Posições sem delimitadores.</summary>
    /// <param name="remessa">Dados da remessa.</param>
    /// <returns>Linhas na ordem header, lotes, trailer.</returns>
    public static IReadOnlyList<string> GerarLinhas(Remessa240 remessa)
    {
        ArgumentNullException.ThrowIfNull(remessa);
        Validar(remessa);

        var perfil = remessa.Perfil ?? PerfilBanco240.Obter(remessa.Banco);
        var headerArquivo = PerfilBanco240.Aplicar(MontarHeaderArquivo(remessa, perfil), perfil.AjustesHeaderArquivo);
        if (remessa.Banco.Codigo == 341)
        {
            headerArquivo = PerfilBanco240.Aplicar(headerArquivo, AjustesBanco240.HeaderArquivoItau(remessa));
        }

        var linhas = new List<string> { headerArquivo };

        var numeroLote = 0;
        foreach (var lote in remessa.LotesCobranca)
        {
            numeroLote++;
            linhas.AddRange(GerarLoteCobranca(remessa, perfil, lote, numeroLote));
        }

        foreach (var lote in remessa.LotesPagamento)
        {
            numeroLote++;
            linhas.AddRange(GerarLotePagamento(remessa, perfil, lote, numeroLote));
        }

        linhas.Add(RegistroCnab<TrailerArquivo240>.Escrever(new TrailerArquivo240
        {
            Banco = remessa.Banco.Codigo,
            Lote = 9999,
            TipoRegistro = Codigos240.TrailerArquivo,
            QuantidadeLotes = numeroLote,
            QuantidadeRegistros = linhas.Count + 1,
            QuantidadeContasConciliacao = 0,
        }));
        return linhas;
    }

    private static string MontarHeaderArquivo(Remessa240 remessa, PerfilBanco240 perfil)
    {
        if (remessa.Banco.Codigo == 33)
        {
            return MontarHeaderArquivoSantander(remessa, perfil);
        }

        var conta = remessa.Cedente.Conta;
        return RegistroCnab<HeaderArquivo240>.Escrever(new HeaderArquivo240
        {
            Banco = remessa.Banco.Codigo,
            Lote = 0,
            TipoRegistro = Codigos240.HeaderArquivo,
            TipoInscricaoEmpresa = remessa.Cedente.Documento.TipoInscricao,
            NumeroInscricaoEmpresa = Insercao(remessa.Cedente.Documento, 14),
            Convenio = remessa.Banco.Codigo == 1 && remessa.LotesCobranca.Count > 0
                ? ConvenioCobrancaBb(remessa, teste: false)
                : remessa.Convenio.PadRight(20),
            Agencia = inteiro(conta.Agencia, 5, "Agência"),
            DvAgencia = conta.DvAgencia ?? string.Empty,
            Conta = ContaNoHeaderArquivo(remessa, perfil, conta),
            DvConta = conta.DvConta ?? string.Empty,
            DvAgenciaConta = conta.DvAgenciaConta ?? string.Empty,
            NomeEmpresa = remessa.Cedente.Nome,
            NomeBanco = perfil.NomeBanco,
            CodigoRemessaRetorno = Codigos240.Remessa,
            DataGeracao = remessa.DataGeracao,
            HoraGeracao = int.Parse(remessa.HoraGeracao.ToString("HHmmss", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
            NumeroSequencialArquivo = remessa.NumeroSequencialArquivo,
            VersaoLayout = perfil.VersaoLayoutArquivo,
            Densidade = Codigos240.DensidadePadrao,
        });
    }

    private static IEnumerable<string> GerarLoteCobranca(
        Remessa240 remessa,
        PerfilBanco240 perfil,
        LoteCobranca lote,
        int numeroLote)
    {
        var conta = remessa.Cedente.Conta;
        var convenio = ConvenioCobranca(remessa, perfil);
        if (remessa.Banco.Codigo == 33)
        {
            yield return MontarHeaderLoteSantander(remessa, perfil, numeroLote);
        }
        else
        {
            var header = RegistroCnab<HeaderLoteCobranca240>.Escrever(new HeaderLoteCobranca240
            {
                Banco = remessa.Banco.Codigo,
                Lote = numeroLote,
                TipoRegistro = Codigos240.HeaderLote,
                TipoOperacao = perfil.OperacaoCobrancaRemessa.ToString(),
                TipoServico = int.Parse(Codigos240.ServicoCobranca, CultureInfo.InvariantCulture),
                VersaoLayoutLote = perfil.VersaoLayoutLoteCobranca,
                TipoInscricaoEmpresa = remessa.Cedente.Documento.TipoInscricao,
                NumeroInscricaoEmpresa = Insercao(remessa.Cedente.Documento, 15),
                Convenio = convenio,
                Agencia = inteiro(conta.Agencia, 5, "Agência"),
                DvAgencia = conta.DvAgencia ?? string.Empty,
                Conta = longo(conta.Conta, 12, "Conta"),
                DvConta = conta.DvConta ?? string.Empty,
                DvAgenciaConta = conta.DvAgenciaConta ?? string.Empty,
                NomeEmpresa = remessa.Cedente.Nome,
                NumeroRemessaRetorno = remessa.NumeroRemessaRetorno ?? remessa.NumeroSequencialArquivo,
                DataGravacao = remessa.DataGeracao,
            });
            header = PerfilBanco240.Aplicar(header, perfil.AjustesHeaderLoteCobranca);
            if (remessa.Banco.Codigo == 341)
            {
                header = PerfilBanco240.Aplicar(header, AjustesBanco240.HeaderLoteItau(remessa));
            }

            yield return header;
        }

        var sequencial = 0;
        var contadores = new Dictionary<CarteiraCobranca240, (int Quantidade, decimal Valor)>();
        foreach (var titulo in lote.Titulos)
        {
            titulo.Validar();
            sequencial++;
            var movimento = remessa.Opcoes.CodigoMovimentoRemessa;
            var juros = JurosSegmentoP(remessa.Banco.Codigo, titulo);
            var protesto = ProtestoSegmentoP(remessa.Banco.Codigo, movimento, titulo.Protesto);

            var p = new SegmentoP240
            {
                Banco = remessa.Banco.Codigo,
                Lote = numeroLote,
                TipoRegistro = Codigos240.Detalhe,
                Sequencial = sequencial,
                CodigoMovimento = movimento,
                Agencia = inteiro(conta.Agencia, 5, "Agência"),
                DvAgencia = conta.DvAgencia ?? string.Empty,
                Conta = ContaNoSegmentoP(remessa, perfil, conta),
                DvConta = conta.DvConta ?? string.Empty,
                DvAgenciaConta = conta.DvAgenciaConta ?? string.Empty,
                NossoNumero = NossoNumeroNoSegmentoP(remessa, lote.Cedente, titulo),
                Carteira = CodigoCarteira(remessa, titulo),
                FormaCadastramento = 1,
                TipoDocumento = "1",
                IdentificacaoEmissao = 2,
                IdentificacaoDistribuicao = "2",
                NumeroDocumento = titulo.NumeroDocumento,
                DataVencimento = titulo.DataVencimento,
                Valor = titulo.Valor,
                Especie = OpcoesGeracao240.CodigoEspecie(remessa, titulo.Especie),
                Aceite = titulo.Aceite ? "S" : "N",
                DataEmissao = titulo.DataEmissao,
                CodigoJurosMora = juros.Codigo,
                DataJurosMora = titulo.Juros?.DataInicio,
                ValorJurosMora = juros.Valor,
                CodigoDesconto = titulo.Desconto is null ? 0 : 1,
                DataDesconto = titulo.Desconto?.DataLimite,
                ValorDesconto = titulo.Desconto?.Valor,
                ValorAbatimento = titulo.Abatimento,
                IdentificacaoTituloEmpresa = titulo.NumeroDocumento,
                CodigoProtesto = protesto.Codigo,
                DiasProtesto = protesto.Dias,
                CodigoMoeda = Codigos240.MoedaRealCodigo,
            };
            string linhaP;
            if (remessa.Banco.Codigo == 33)
            {
                linhaP = RegistroCnab<SegmentoPSantander240>.Escrever(
                    MontarSegmentoPSantander(remessa, titulo, numeroLote, sequencial, movimento));
            }
            else
            {
                linhaP = PerfilBanco240.Aplicar(RegistroCnab<SegmentoP240>.Escrever(p), perfil.AjustesSegmentoP);
                if (remessa.Banco.Codigo == 341)
                {
                    linhaP = PerfilBanco240.Aplicar(linhaP, AjustesBanco240.SegmentoPItau(remessa, titulo));
                }
                else if (remessa.Banco.Codigo == 237)
                {
                    var carteiraBradesco = DigitosSomente(titulo.Carteira, 2, "Carteira");
                    linhaP = PerfilBanco240.Aplicar(
                        linhaP,
                        AjustesBanco240.SegmentoPBradesco(remessa.CodigoProduto, carteiraBradesco, titulo));
                }
            }

            yield return linhaP;

            sequencial++;
            var q = MontarSegmentoQ(remessa, perfil, titulo, numeroLote, sequencial, movimento);
            var linhaQ = PerfilBanco240.Aplicar(RegistroCnab<SegmentoQ240>.Escrever(q), perfil.AjustesSegmentoQ);
            if (remessa.Banco.Codigo == 341)
            {
                linhaQ = PerfilBanco240.Aplicar(linhaQ, AjustesBanco240.SegmentoQItau());
            }

            yield return linhaQ;

            if (CalculadoraDeTotais.ExigeSegmentoR(titulo))
            {
                sequencial++;
                yield return PerfilBanco240.Aplicar(
                    RegistroCnab<SegmentoR240>.Escrever(MontarSegmentoR(
                        remessa, titulo, numeroLote, sequencial, movimento)), perfil.AjustesSegmentoR);
            }

            var carteira = remessa.Opcoes.ClassificarCarteira(titulo);
            var atual = contadores.TryGetValue(carteira, out var valor) ? valor : (Quantidade: 0, Valor: 0m);
            contadores[carteira] = (atual.Quantidade + 1, atual.Valor + titulo.Valor);
        }

        yield return RegistroCnab<TrailerLoteCobranca240>.Escrever(new TrailerLoteCobranca240
        {
            Banco = remessa.Banco.Codigo,
            Lote = numeroLote,
            TipoRegistro = Codigos240.TrailerLote,
            // G057: header de lote + detalhes + trailer de lote.
            QuantidadeRegistros = sequencial + 2,
            QuantidadeSimples = Quantidade(contadores, CarteiraCobranca240.Simples),
            ValorSimples = Valor(contadores, CarteiraCobranca240.Simples),
            QuantidadeVinculada = Quantidade(contadores, CarteiraCobranca240.Vinculada),
            ValorVinculada = Valor(contadores, CarteiraCobranca240.Vinculada),
            QuantidadeCaucionada = Quantidade(contadores, CarteiraCobranca240.Caucionada),
            ValorCaucionada = Valor(contadores, CarteiraCobranca240.Caucionada),
            QuantidadeDescontada = Quantidade(contadores, CarteiraCobranca240.Descontada),
            ValorDescontada = Valor(contadores, CarteiraCobranca240.Descontada),
            FillerInicial = string.Empty,
            NumeroAvisoLancamento = string.Empty,
        });
    }

    private static IEnumerable<string> GerarLotePagamento(
        Remessa240 remessa,
        PerfilBanco240 perfil,
        LotePagamento lote,
        int numeroLote)
    {
        var conta = remessa.Cedente.Conta;
        var primeiroTipo = lote.Pagamentos.Count > 0
            ? CalculadoraDeTotais.TipoEfetivo(lote.Pagamentos[0])
            : TipoPagamento.CreditoEmConta;
        var header = RegistroCnab<HeaderLotePagamento240>.Escrever(new HeaderLotePagamento240
        {
            Banco = remessa.Banco.Codigo,
            Lote = numeroLote,
            TipoRegistro = Codigos240.HeaderLote,
            TipoOperacao = Codigos240.OperacaoPagamento.ToString(),
            TipoServico = int.Parse(Servico(primeiroTipo), CultureInfo.InvariantCulture),
            FormaLancamento = remessa.Opcoes.MapaFormaLancamento[primeiroTipo],
            VersaoLayoutLote = remessa.Banco.Codigo == 33 && primeiroTipo == TipoPagamento.PixQrCode
                ? 30 : perfil.VersaoLayoutLotePagamento,
            TipoInscricaoEmpresa = remessa.Cedente.Documento.TipoInscricao,
            NumeroInscricaoEmpresa = Insercao(remessa.Cedente.Documento, 14),
            Convenio = remessa.Convenio.PadRight(20),
            Agencia = inteiro(conta.Agencia, 5, "Agência"),
            DvAgencia = conta.DvAgencia ?? string.Empty,
            Conta = longo(conta.Conta, 12, "Conta"),
            DvConta = conta.DvConta ?? string.Empty,
            DvAgenciaConta = conta.DvAgenciaConta ?? string.Empty,
            NomeEmpresa = remessa.Cedente.Nome,
            IndicativoFormaPagamento = 0,
        });
        yield return PerfilBanco240.Aplicar(header, perfil.AjustesHeaderLotePagamento);

        var sequencial = 0;
        decimal soma = 0;
        foreach (var pagamento in lote.Pagamentos)
        {
            pagamento.Validar();
            soma += pagamento.Valor;
            sequencial++;
            switch (CalculadoraDeTotais.TipoEfetivo(pagamento))
            {
                case TipoPagamento.BoletoCodigoBarras:
                case TipoPagamento.PixQrCode:
                    foreach (var linha in GerarJ(remessa, pagamento, numeroLote, sequencial))
                    {
                        yield return linha;
                    }

                    sequencial++; // J-52 consome o próximo NSR
                    break;
                case TipoPagamento.TributoCodigoBarras:
                    yield return RegistroCnab<SegmentoO240>.Escrever(MontarSegmentoO(
                        remessa, pagamento, numeroLote, sequencial));
                    break;
                default:
                    yield return PerfilBanco240.Aplicar(
                        RegistroCnab<SegmentoA240>.Escrever(MontarSegmentoA(
                            remessa, pagamento, numeroLote, sequencial)), perfil.AjustesSegmentoA);
                    sequencial++;
                    yield return PerfilBanco240.Aplicar(MontarSegmentoB(
                        remessa, perfil, pagamento, numeroLote, sequencial), perfil.AjustesSegmentoB);
                    break;
            }
        }

        // O NSR final é sequencial + 1 quando o último lançamento usou A+B
        // (o incremento extra de B); ajustamos como o maior NSR emitido.
        var quantidadeRegistros = sequencial + 2;
        yield return PerfilBanco240.Aplicar(
            RegistroCnab<TrailerLotePagamento240>.Escrever(new TrailerLotePagamento240
            {
                Banco = remessa.Banco.Codigo,
                Lote = numeroLote,
                TipoRegistro = Codigos240.TrailerLote,
                QuantidadeRegistros = quantidadeRegistros,
                SomatoriaValores = decimal.Round(soma, 2, MidpointRounding.ToEven),
            }), perfil.AjustesTrailerLotePagamento);
    }

    private static IEnumerable<string> GerarJ(
        Remessa240 remessa, Pagamento pagamento, int lote, int sequencial)
    {
        var pix = pagamento.Tipo == TipoPagamento.PixQrCode ? PixQrCode240.Ler(pagamento.CodigoDeBarras!) : null;
        if (pix?.ValorEstatico is { } valorEstatico && valorEstatico != pagamento.Valor)
        {
            throw new ArgumentException("Valor do pagamento difere do valor fixo no BR Code Pix.", nameof(pagamento));
        }

        var santanderPix = pix is not null && remessa.Banco.Codigo == 33;
        var codigo = pix is null ? ValidarBoleto(pagamento.CodigoDeBarras!) : string.Empty;
        var j = RegistroCnab<SegmentoJ240>.Escrever(new SegmentoJ240
        {
            Banco = remessa.Banco.Codigo,
            Lote = lote,
            TipoRegistro = Codigos240.Detalhe,
            Sequencial = sequencial,
            CodigoBarras = pix is not null && !santanderPix ? new string('0', 44) : codigo,
            NomeBeneficiario = pagamento.NomeFavorecido,
            DataVencimento = pix is null ? CodigoDeBarras.LerVencimento(codigo, pagamento.Data) : null,
            ValorTitulo = pix is null ? CodigoDeBarras.LerValor(codigo) : 0m,
            DataPagamento = pagamento.Data,
            ValorPagamento = pagamento.Valor,
            CodigoMoeda = santanderPix ? 0 : Codigos240.MoedaRealCodigo,
            NumeroDocumentoEmpresa = pagamento.NumeroDocumento,
        });
        yield return j;

        var j52 = RegistroCnab<SegmentoJ52_240>.Escrever(new SegmentoJ52_240
        {
            Banco = remessa.Banco.Codigo,
            Lote = lote,
            TipoRegistro = Codigos240.Detalhe,
            Sequencial = sequencial + 1,
            TipoInscricaoPagador = remessa.Cedente.Documento.TipoInscricao,
            NumeroInscricaoPagador = Insercao(remessa.Cedente.Documento, 15),
            NomePagador = remessa.Cedente.Nome,
            TipoInscricaoBeneficiario = pagamento.DocumentoFavorecido.TipoInscricao,
            NumeroInscricaoBeneficiario = Insercao(pagamento.DocumentoFavorecido, 15),
            NomeBeneficiario = pagamento.NomeFavorecido,
        });
        yield return pix is null ? j52 : j52[..131] + pix.Endereco.PadRight(79)
            + (santanderPix ? string.Empty : pix.TxId).PadRight(30);
    }

    private static string ValidarBoleto(string entrada)
    {
        var digitos = LinhaDigitavel.ExtrairDigitos(entrada);
        if (digitos.Length == LinhaDigitavel.TamanhoDigitos)
        {
            if (LinhaDigitavel.ConferirDvs(digitos))
            {
                return LinhaDigitavel.ParaCodigoDeBarras(digitos);
            }
        }
        else if (CodigoDeBarras.ConferirDvGeral(digitos))
        {
            return digitos;
        }

        throw new ArgumentException("Dígito verificador do boleto não confere.", nameof(entrada));
    }

    private static SegmentoO240 MontarSegmentoO(
        Remessa240 remessa, Pagamento pagamento, int lote, int sequencial)
    {
        // Segmento O (N001): código de barras de 44 posições. A linha de 48
        // é convertida e tem todos os DVs conferidos; a arrecadação não tem
        // fator de vencimento, então 92-99 fica zerada (não se inventa data).
        var barras = Arrecadacao.Normalizar(pagamento.CodigoDeBarras!);

        // FEBRABAN arrecadação v08, seção 05: identificador 6 ou 8 significa
        // VALOR EFETIVO (o campo valor é o que deve ser pago). Quando o código
        // traz valor efetivo, o valor do pagamento tem de coincidir; com 7/9
        // o campo é uma referência e o pagamento pode ter valor próprio.
        if (barras[2] is '6' or '8')
        {
            var valorCodigo = Arrecadacao.LerValor(barras);
            var valorPagamento = decimal.Round(pagamento.Valor, 2, MidpointRounding.ToEven);
            if (valorCodigo != valorPagamento)
            {
                throw new ArgumentException(
                    $"Valor do pagamento {valorPagamento.ToString("0.00", CultureInfo.InvariantCulture)} difere do "
                        + $"valor efetivo do código de barras de arrecadação "
                        + $"{valorCodigo.ToString("0.00", CultureInfo.InvariantCulture)}.",
                    nameof(pagamento));
            }
        }

        return new SegmentoO240
        {
            Banco = remessa.Banco.Codigo,
            Lote = lote,
            TipoRegistro = Codigos240.Detalhe,
            Sequencial = sequencial,
            CodigoBarras = barras,
            NomeConcessionaria = pagamento.NomeFavorecido,
            DataVencimento = null,
            DataPagamento = pagamento.Data,
            ValorPagamento = pagamento.Valor,
            NumeroDocumentoEmpresa = pagamento.NumeroDocumento,
        };
    }

    private static SegmentoA240 MontarSegmentoA(
        Remessa240 remessa, Pagamento pagamento, int lote, int sequencial)
    {
        var tipo = pagamento.Tipo;
        return new SegmentoA240
        {
            Banco = remessa.Banco.Codigo,
            Lote = lote,
            TipoRegistro = Codigos240.Detalhe,
            Sequencial = sequencial,
            CamaraCentralizadora = remessa.Opcoes.MapaCamara.TryGetValue(tipo, out var camara) ? camara : 0,
            BancoFavorecido = pagamento.BancoDestino?.Codigo ?? remessa.Banco.Codigo,
            AgenciaFavorecido = inteiro(pagamento.AgenciaDestino ?? "0", 5, "Agência de destino"),
            ContaFavorecido = longo(pagamento.ContaDestino ?? "0", 12, "Conta de destino"),
            DvContaFavorecido = pagamento.DvContaDestino ?? string.Empty,
            NomeFavorecido = pagamento.NomeFavorecido,
            NumeroDocumentoEmpresa = pagamento.NumeroDocumento,
            DataPagamento = pagamento.Data,
            ValorPagamento = pagamento.Valor,
        };
    }

    private static string MontarSegmentoB(
        Remessa240 remessa, PerfilBanco240 perfil, Pagamento pagamento, int lote, int sequencial)
    {
        var documento = pagamento.DocumentoFavorecido;
        if (pagamento.Tipo != TipoPagamento.PixChave && perfil.SegmentoBComEndereco)
        {
            return RegistroCnab<SegmentoBEndereco240>.Escrever(new SegmentoBEndereco240
            {
                Banco = remessa.Banco.Codigo,
                Lote = lote,
                TipoRegistro = Codigos240.Detalhe,
                Sequencial = sequencial,
                TipoInscricaoFavorecido = documento.TipoInscricao,
                NumeroInscricaoFavorecido = Insercao(documento, 14),
                CodigoDocumentoFavorecido = documento.Digitos,
            });
        }

        var chave = pagamento.Chave;
        var forma = pagamento.Tipo == TipoPagamento.PixChave
            ? chave!.Tipo switch
            {
                ChavePix.TipoChave.Celular => "01",
                ChavePix.TipoChave.Email => "02",
                ChavePix.TipoChave.Cpf or ChavePix.TipoChave.Cnpj => "03",
                ChavePix.TipoChave.Aleatoria => "04",
                _ => throw new ArgumentException("Tipo de chave Pix inválido.", nameof(pagamento)),
            }
            : string.Empty;
        if (forma == "03" && chave!.Valor != documento.Digitos)
        {
            throw new ArgumentException("O CPF/CNPJ da chave Pix deve coincidir com o documento do favorecido.", nameof(pagamento));
        }

        var segmento = RegistroCnab<SegmentoB240>.Escrever(new SegmentoB240
        {
            Banco = remessa.Banco.Codigo,
            Lote = lote,
            TipoRegistro = Codigos240.Detalhe,
            Sequencial = sequencial,
            FormaIniciacao = forma,
            TipoInscricaoFavorecido = documento.TipoInscricao,
            NumeroInscricaoFavorecido = Insercao(documento, 14),
        });
        // G101 / Santander G035: o endereço usado pelo DICT é case-sensitive no arquivo.
        return forma is "01" or "02" or "04"
            ? segmento[..127] + chave!.Valor.PadRight(99) + segmento[226..]
            : segmento;
    }

    private static string MontarHeaderArquivoSantander(Remessa240 remessa, PerfilBanco240 perfil) =>
        RegistroCnab<HeaderArquivoSantander240>.Escrever(new HeaderArquivoSantander240
        {
            Banco = remessa.Banco.Codigo,
            Lote = 0,
            TipoRegistro = Codigos240.HeaderArquivo,
            TipoInscricaoEmpresa = remessa.Cedente.Documento.TipoInscricao,
            NumeroInscricaoEmpresa = Insercao(remessa.Cedente.Documento, 15),
            CodigoTransmissao = remessa.Convenio.PadRight(15),
            NomeEmpresa = remessa.Cedente.Nome,
            NomeBanco = perfil.NomeBanco,
            CodigoRemessaRetorno = Codigos240.Remessa,
            DataGeracao = remessa.DataGeracao,
            HoraGeracao = int.Parse(remessa.HoraGeracao.ToString("HHmmss", CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
            NumeroSequencialArquivo = remessa.NumeroSequencialArquivo,
            VersaoLayout = perfil.VersaoLayoutArquivo,
        });

    private static string MontarHeaderLoteSantander(Remessa240 remessa, PerfilBanco240 perfil, int numeroLote) =>
        RegistroCnab<HeaderLoteCobrancaSantander240>.Escrever(new HeaderLoteCobrancaSantander240
        {
            Banco = remessa.Banco.Codigo,
            Lote = numeroLote,
            TipoRegistro = Codigos240.HeaderLote,
            TipoOperacao = perfil.OperacaoCobrancaRemessa.ToString(),
            TipoServico = 1,
            VersaoLayoutLote = perfil.VersaoLayoutLoteCobranca,
            TipoInscricaoEmpresa = remessa.Cedente.Documento.TipoInscricao,
            NumeroInscricaoEmpresa = Insercao(remessa.Cedente.Documento, 15),
            CodigoTransmissao = remessa.Convenio.PadRight(15),
            NomeBeneficiario = remessa.Cedente.Nome,
            NumeroRemessaRetorno = remessa.NumeroRemessaRetorno ?? remessa.NumeroSequencialArquivo,
            DataGravacao = remessa.DataGeracao,
        });

    private static SegmentoPSantander240 MontarSegmentoPSantander(
        Remessa240 remessa, Titulo titulo, int numeroLote, int sequencial, int movimento)
    {
        var conta = remessa.Cedente.Conta;
        var nosso = SomenteDigitos(titulo.NossoNumero, "Nosso Número Santander");
        var nossoComDv = nosso.Length switch
        {
            12 => Santander.ComporNossoNumero(nosso),
            13 when Santander.CalcularDvNossoNumero(nosso[..12]) == nosso[12] - '0' => nosso,
            _ => throw new ArgumentException(
                "Nosso número Santander deve ter 12 dígitos (sem DV) ou 13 com DV válido.", "NossoNumero"),
        };
        var juros = JurosSegmentoP(remessa.Banco.Codigo, titulo);
        var jurosSantander = JurosSantander(titulo, juros.Codigo);
        var protesto = ProtestoSegmentoP(remessa.Banco.Codigo, movimento, titulo.Protesto);
        return new SegmentoPSantander240
        {
            Banco = remessa.Banco.Codigo,
            Lote = numeroLote,
            TipoRegistro = Codigos240.Detalhe,
            Sequencial = sequencial,
            CodigoMovimento = movimento,
            Agencia = inteiro(conta.Agencia, 4, "Agência"),
            DvAgencia = conta.DvAgencia ?? string.Empty,
            Conta = longo(conta.Conta, 9, "Conta"),
            DvConta = conta.DvConta ?? string.Empty,
            NossoNumero = nossoComDv.PadLeft(13, '0'),
            Carteira = CodigoCarteira(remessa, titulo),
            FormaCadastramento = 1,
            TipoDocumento = "1",
            NumeroDocumento = titulo.NumeroDocumento,
            DataVencimento = titulo.DataVencimento,
            Valor = titulo.Valor,
            Especie = OpcoesGeracao240.CodigoEspecie(remessa, titulo.Especie),
            Aceite = "N",
            DataEmissao = titulo.DataEmissao,
            CodigoJurosMora = jurosSantander.Codigo,
            DataJurosMora = jurosSantander.Data,
            ValorJurosMora = juros.Valor,
            CodigoDesconto = titulo.Desconto is null ? 0 : 1,
            DataDesconto = titulo.Desconto?.DataLimite,
            ValorDesconto = titulo.Desconto?.Valor,
            ValorAbatimento = titulo.Abatimento,
            IdentificacaoTituloEmpresa = titulo.NumeroDocumento,
            CodigoProtesto = protesto.Codigo,
            DiasProtesto = protesto.Dias,
        };
    }

    /// <summary>
    /// Santander H7815 V6, notas 21 e 22. Nota 22: "Informar nesse campo a
    /// data do vencimento nos casos de código de mora 1,2 ou 4"; com 5
    /// (tolerância valor por dia) ou 6 (tolerância taxa mensal) a data pode
    /// ser maior que o vencimento, e "Após esta data passará a ser cobrado"
    /// o juro. A data gravada é, então, o último dia sem juros:
    /// <see cref="Juros.DataInicio"/> − 1 dia. Se cai no vencimento ou antes,
    /// grava 1/2 com o vencimento (o juro não corre antes dele); se cai
    /// depois, 5 no lugar de 1 e 6 no lugar de 2. Antes saía 1/2 com a data
    /// de início, que a nota 22 não aceita.
    /// </summary>
    private static (int Codigo, DateOnly? Data) JurosSantander(Titulo titulo, int codigo)
    {
        if (titulo.Juros is not { } juros || titulo.DataVencimento is not { } vencimento)
        {
            return (codigo, titulo.Juros?.DataInicio);
        }

        var ultimoDiaSemJuros = juros.DataInicio.AddDays(-1);
        if (ultimoDiaSemJuros <= vencimento)
        {
            return (codigo, vencimento);
        }

        return (codigo switch
        {
            1 => 5,
            2 => 6,
            _ => codigo,
        }, ultimoDiaSemJuros);
    }

    private static SegmentoQ240 MontarSegmentoQ(
        Remessa240 remessa,
        PerfilBanco240 perfil,
        Titulo titulo,
        int numeroLote,
        int sequencial,
        int movimento)
    {
        var pagador = titulo.Pagador;
        var endereco = pagador.Endereco;
        var cep = endereco is null ? "00000000" : endereco.Cep;
        return new SegmentoQ240
        {
            Banco = remessa.Banco.Codigo,
            Lote = numeroLote,
            TipoRegistro = Codigos240.Detalhe,
            Sequencial = sequencial,
            CodigoMovimento = movimento,
            TipoInscricaoPagador = pagador.Documento.TipoInscricao,
            NumeroInscricaoPagador = Insercao(pagador.Documento, 15),
            NomePagador = pagador.Nome,
            EnderecoPagador = endereco is null ? string.Empty : endereco.Logradouro,
            BairroPagador = endereco?.Bairro ?? string.Empty,
            CepPagador = inteiro(cep[..5], 5, "CEP"),
            SufixoCep = inteiro(cep[5..], 3, "Sufixo do CEP"),
            CidadePagador = endereco?.Cidade ?? string.Empty,
            UfPagador = endereco?.Uf ?? string.Empty,
            TipoInscricaoSacador = titulo.SacadorAvalista is null ? 0 : titulo.SacadorAvalista.Documento.TipoInscricao,
            NumeroInscricaoSacador = titulo.SacadorAvalista is null ? string.Empty : Insercao(titulo.SacadorAvalista.Documento, 15),
            NomeSacador = titulo.SacadorAvalista?.Nome ?? string.Empty,
        };
    }

    private static SegmentoR240 MontarSegmentoR(
        Remessa240 remessa, Titulo titulo, int numeroLote, int sequencial, int movimento) => new()
        {
            Banco = remessa.Banco.Codigo,
            Lote = numeroLote,
            TipoRegistro = Codigos240.Detalhe,
            Sequencial = sequencial,
            CodigoMovimento = movimento,
            // G073: '1' valor fixo, '2' percentual. Sem multa (R emitido só por
            // mensagens), '0': BB 14.3R "Caso não tenha multa, informar '0'";
            // Itaú nota 31 "0 – não registra a multa". Antes saía em branco.
            CodigoMulta = titulo.Multa is null ? "0" : titulo.Multa.Tipo == TipoMulta.Valor ? "1" : "2",
            DataMulta = titulo.Multa?.DataInicio,
            ValorMulta = titulo.Multa?.Valor,
            Mensagem3 = titulo.Instrucoes.Count > 0 ? titulo.Instrucoes[0] : string.Empty,
            Mensagem4 = titulo.Instrucoes.Count > 1 ? titulo.Instrucoes[1] : string.Empty,
        };

    /// <summary>
    /// Código (27.3P, posição 118) e valor (29.3P, 127-141) dos juros de mora
    /// do segmento P.
    /// </summary>
    /// <remarks>
    /// FEBRABAN 240 V10.9, nota C018 (p. 150): '1' = valor por dia,
    /// '2' = taxa mensal, '3' = isento. Não há código de taxa diária: antes,
    /// <see cref="TipoJuros.PercentualDiario"/> saía com '2', isto é, 0,1% ao
    /// dia era declarado ao banco como 0,1% ao mês (30 vezes menos juros).
    /// Regras:
    /// <list type="bullet">
    /// <item>Valor por dia: '1' com o valor.</item>
    /// <item>Percentual diário: '1' com o valor por dia em reais
    /// (<see cref="ConversaoJuros.ValorDiarioEmReais"/>). Converter a taxa
    /// diária em mensal (× 30) para usar o '2' não é regra do manual FEBRABAN
    /// (a C018/C020 não citam divisor) e o campo da taxa tem só 2 decimais
    /// (0,0333% × 30 = 0,999% não cabe). O valor por dia declara ao banco
    /// exatamente o que será cobrado; o custo é o arredondamento ao centavo
    /// (títulos pequenos: ver <see cref="ConversaoJuros"/>).</item>
    /// <item>Percentual mensal: '2' com o percentual, exceto Itaú (jan/2017,
    /// p. 9: 118 é complemento '0' e 127-141 é "valor de mora por dia de
    /// atraso"), onde todo percentual vira reais por dia. Santander usa o '2':
    /// a tabela do H7815 V6 (p. 8) diz "2 Decimais" em 127-141 e marca
    /// "5 Decimais" só onde vale (IOF, 166-180), embora a nota 18 fale em 5
    /// decimais para "taxa de juros".</item>
    /// <item>Sem juros: '3' (isento; BB 27.3P, Santander nota 21, Sicredi
    /// 27.3P). Itaú grava '0' (complemento). Sicoob mantém '0': o leiaute do
    /// Sicoob não pôde ser conferido e a BoletoNetCore grava '0'.</item>
    /// </list>
    /// </remarks>
    /// <param name="banco">Código do banco.</param>
    /// <param name="titulo">Título.</param>
    /// <returns>Código C018 e valor para 127-141 (nulo quando isento).</returns>
    private static (int Codigo, decimal? Valor) JurosSegmentoP(int banco, Titulo titulo)
    {
        if (titulo.Juros is not { } juros)
        {
            return (banco is 341 or 756 ? 0 : 3, null);
        }

        return juros.Tipo switch
        {
            TipoJuros.ValorDiario => (1, juros.Valor),
            TipoJuros.PercentualMensal when banco != 341 => (2, juros.Valor),
            _ => (1, ConversaoJuros.ValorDiarioEmReais(titulo)),
        };
    }

    /// <summary>
    /// Código (36.3P, posição 221) e prazo (37.3P, 222-223) de protesto.
    /// <see cref="TipoProtesto.CancelarInstrucao"/> antes saía '2' (protestar
    /// dias úteis), ou seja, um cancelamento pedia protesto. Agora:
    /// <list type="bullet">
    /// <item>Santander (H7815 nota 25) e Sicredi (portal, 36.3P): '9', sem
    /// condição de movimento.</item>
    /// <item>BB (36.3P trata só 1, 2, 3 e 8) e Itaú (nota 18 não tem
    /// cancelamento): rejeitado; o cancelamento é um código de movimento.</item>
    /// <item>Demais (FEBRABAN C026): '9' só com movimento 31, como a nota
    /// exige; com outro movimento, rejeitado.</item>
    /// </list>
    /// Não protestar saía '0' (fora da C026) e negativar saía '9'
    /// (cancelamento); os códigos de cada domínio estão abaixo. O prazo só é
    /// gravado para protesto e negativação.
    /// </summary>
    private static (int Codigo, int Dias) ProtestoSegmentoP(int banco, int movimento, Protesto? protesto)
    {
        if (protesto?.Tipo is TipoProtesto.CancelarInstrucao)
        {
            return banco switch
            {
                33 or 748 => (9, 0),
                1 or 341 => throw new ArgumentException(
                    $"Banco {banco:000} não tem código de cancelamento de protesto no segmento P (posição 221); "
                    + "envie o cancelamento como código de movimento (sustar protesto).",
                    nameof(protesto)),
                _ when movimento != 31 => throw new ArgumentException(
                    "Cancelamento de protesto automático (código '9', FEBRABAN C026) só vale com o código de "
                    + $"movimento remessa 31; o movimento informado é {movimento:00}.",
                    nameof(protesto)),
                _ => (9, 0),
            };
        }

        return protesto?.Tipo switch
        {
            // Sem instrução: o Itaú tem '0' (nota 18); o Santander, '0' = não
            // protestar (nota 25). Os outros domínios não têm "sem instrução":
            // '3' = não protestar.
            null => (banco is 33 or 341 ? 0 : 3, 0),
            TipoProtesto.Nenhum => (banco == 33 ? 0 : 3, 0),
            TipoProtesto.ProtestarDiasCorridos => (1, PrazoProtesto(banco, protesto.Dias)),
            TipoProtesto.NegativarDiasCorridos => banco switch
            {
                // Itaú nota 18: '7' negativar dias corridos ('8' é "não negativar").
                341 => (7, protesto.Dias),
                33 => throw new ArgumentException(
                    "Santander não tem código de negativação no segmento P (H7815 nota 25: 0, 1, 2, 3 ou 9).",
                    nameof(protesto)),
                // C026, BB 36.3P e Sicredi 36.3P: '8' = negativação sem protesto.
                _ => (8, PrazoProtesto(banco == 1 ? 0 : banco, protesto.Dias)),
            },
            _ => throw new ArgumentOutOfRangeException(nameof(protesto), protesto.Tipo, "Tipo de protesto desconhecido."),
        };
    }

    /// <summary>
    /// Prazo em dias corridos (37.3P). BB, Particularidades 37.3P: "Para
    /// código '1' – é possível, de 6 a 29 dias, 35º, 40º, dia corrido" (para
    /// negativação, de 01 a 99: o chamador passa banco 0). Sicredi, portal
    /// 37.3P: 03 ou 04 são lidos como dias úteis, então um prazo em dias
    /// corridos precisa ser maior que 4. Outros bancos: o prazo validado em
    /// <see cref="Protesto.Validar"/> (3 a 99).
    /// </summary>
    private static int PrazoProtesto(int banco, int dias) => banco switch
    {
        1 when dias is not ((>= 6 and <= 29) or 35 or 40) => throw new ArgumentException(
            $"BB aceita protesto em dias corridos de 6 a 29, 35 ou 40 dias (Particularidades 37.3P); informado: {dias}.",
            nameof(dias)),
        748 when dias is 3 or 4 => throw new ArgumentException(
            $"Sicredi lê prazo 03 ou 04 como dias úteis (portal, 37.3P); para dias corridos informe de 5 a 99. Informado: {dias}.",
            nameof(dias)),
        _ => dias,
    };

    /// <summary>
    /// Código da carteira do segmento P (posição 58, campo 14.3P). Antes era o
    /// último dígito de <see cref="Titulo.Carteira"/>, o que transformava a
    /// carteira BB "109" em 9 e a CAIXA "14" em 4 ("descontada"). Agora:
    /// <list type="bullet">
    /// <item>BB: tabela C006 da publicação "Particularidades BB — Leiaute CNAB
    /// 240" (novembro/2026): 1 = carteira 11/12 simples; 2/3 = carteira 11/17
    /// vinculada/caucionada e carteira 31; 4 = carteira 11/17 descontada e
    /// carteira 51; 7 = carteira 17 simples.</item>
    /// <item>Santander: nota 5 do H7815 v6 (fevereiro/2023): 1 = simples,
    /// 3 = caucionada, 4 = descontada (não há código para vinculada).</item>
    /// <item>Demais bancos: C006 FEBRABAN V10.9: 1 = simples, 2 = vinculada,
    /// 3 = caucionada, 4 = descontada.</item>
    /// </list>
    /// A modalidade vem de <see cref="OpcoesGeracao240.ClassificarCarteira"/>,
    /// a mesma que alimenta os totais por carteira do trailer de lote.
    /// Combinações sem código publicado são rejeitadas.
    /// </summary>
    private static int CodigoCarteira(Remessa240 remessa, Titulo titulo)
    {
        var modalidade = remessa.Opcoes.ClassificarCarteira(titulo);
        switch (remessa.Banco.Codigo)
        {
            case 1:
                var carteira = new string([.. titulo.Carteira.Where(char.IsAsciiDigit)]);
                if (carteira.Length == 0)
                {
                    carteira = remessa.CarteiraBb;
                }

                return (carteira, modalidade) switch
                {
                    ("11" or "12", CarteiraCobranca240.Simples) => 1,
                    ("17", CarteiraCobranca240.Simples) => 7,
                    ("11" or "17" or "31", CarteiraCobranca240.Vinculada) => 2,
                    ("11" or "17" or "31", CarteiraCobranca240.Caucionada) => 3,
                    ("31", CarteiraCobranca240.Simples) => 2,
                    ("11" or "17" or "51", CarteiraCobranca240.Descontada) => 4,
                    ("51", CarteiraCobranca240.Simples) => 4,
                    _ => throw new ArgumentException(
                        $"Carteira BB '{titulo.Carteira}' na modalidade {modalidade} não tem código C006 publicado "
                            + "(Particularidades BB: carteiras 11, 12, 17, 31 e 51).",
                        nameof(remessa)),
                };
            case 33:
                return modalidade switch
                {
                    CarteiraCobranca240.Simples => 1,
                    CarteiraCobranca240.Caucionada => 3,
                    CarteiraCobranca240.Descontada => 4,
                    _ => throw new ArgumentException(
                        $"Santander não publica tipo de cobrança para a modalidade {modalidade} (H7815, nota 5).",
                        nameof(remessa)),
                };
            default:
                return modalidade switch
                {
                    CarteiraCobranca240.Simples => 1,
                    CarteiraCobranca240.Vinculada => 2,
                    CarteiraCobranca240.Caucionada => 3,
                    CarteiraCobranca240.Descontada => 4,
                    _ => throw new ArgumentOutOfRangeException(nameof(remessa), modalidade, "Modalidade de carteira desconhecida."),
                };
        }
    }

    /// <summary>
    /// Convênio de cobrança BB com 20 posições: convênio (9, zeros à esquerda)
    /// + "0014" (cobrança cedente) + carteira (2) + variação (3) + 2 brancos,
    /// ou "TS" no header de lote de um arquivo de teste. Particularidades BB —
    /// Leiaute CNAB 240 (novembro/2026), campos 07.0 (header de arquivo 33-52)
    /// e 11.1 (header de lote 34-53).
    /// </summary>
    private static string ConvenioCobrancaBb(Remessa240 remessa, bool teste) =>
        DigitosSomente(remessa.Convenio, 9, "Convênio BB")
            + "0014"
            + DigitosSomente(remessa.CarteiraBb, 2, "CarteiraBb")
            + DigitosSomente(remessa.VariacaoCarteiraBb, 3, "VariacaoCarteiraBb")
            + (teste ? "TS" : "  ");

    private static string Servico(TipoPagamento tipo) => tipo switch
    {
        TipoPagamento.PixChave or TipoPagamento.PixQrCode or TipoPagamento.Ted or TipoPagamento.Doc
            or TipoPagamento.CreditoEmConta => Codigos240.ServicoPagamentoFornecedores,
        _ => Codigos240.ServicoPagamentoFornecedores,
    };

    private static string ConvenioCobranca(Remessa240 remessa, PerfilBanco240 perfil)
    {
        if (remessa.Banco.Codigo == 104 && !string.IsNullOrWhiteSpace(remessa.CodigoBeneficiario))
        {
            return remessa.CodigoBeneficiario.PadLeft(7, '0') + new string('0', 13);
        }

        if (remessa.Banco.Codigo == 1)
        {
            return ConvenioCobrancaBb(remessa, remessa.RemessaTesteBb);
        }

        return remessa.Convenio.PadRight(20);
    }

    private static long ContaNoSegmentoP(Remessa240 remessa, PerfilBanco240 perfil, ContaBancaria conta)
    {
        if (remessa.Banco.Codigo == 104 && !string.IsNullOrWhiteSpace(remessa.CodigoBeneficiario))
        {
            return long.Parse(
                remessa.CodigoBeneficiario.PadLeft(7, '0') + new string('0', 5),
                CultureInfo.InvariantCulture);
        }

        return longo(conta.Conta, 12, "Conta");
    }

    private static long ContaNoHeaderArquivo(Remessa240 remessa, PerfilBanco240 perfil, ContaBancaria conta)
    {
        if (remessa.Banco.Codigo == 104 && !string.IsNullOrWhiteSpace(remessa.CodigoBeneficiario))
        {
            // SIGCB 67.118 v031: 59-65 = código do beneficiário (7), 66-71 = zeros.
            return long.Parse(
                remessa.CodigoBeneficiario.PadLeft(7, '0') + new string('0', 5),
                CultureInfo.InvariantCulture);
        }

        return longo(conta.Conta, 12, "Conta");
    }

    private static string NossoNumeroNoSegmentoP(Remessa240 remessa, Cedente cedente, Titulo titulo)
    {
        if (remessa.Banco.Codigo == 104)
        {
            // SIGCB 67.118 v031: 38-39 filler, 40 modalidade SINCO (fixo "0"),
            // 41-42 modalidade SIGCB (G069: "14" beneficiário / "11" CAIXA),
            // 43-57 identificação do título (15 posições).
            var modalidade = remessa.Opcoes.ModalidadeCarteiraCaixa;
            if (modalidade.Length != 2 || !modalidade.All(char.IsAsciiDigit))
            {
                throw new ArgumentException("Modalidade da carteira CAIXA deve ter 2 dígitos.", nameof(remessa));
            }

            return "  " + "0" + modalidade + titulo.NossoNumero.PadLeft(15, '0');
        }

        var nn = SomenteDigitos(titulo.NossoNumero, "Nosso Número");
        return remessa.Banco.Codigo switch
        {
            1 => NossoNumeroBB(remessa, nn),
            208 => Validar(nn, 11, "BTG", () => Btg.ValidarNossoNumero(nn)),
            748 => NossoNumeroCooperativa(nn, cedente, sicredi: true),
            756 => NossoNumeroCooperativa(nn, cedente, sicredi: false),
            _ => titulo.NossoNumero,
        };
    }

    /// <summary>
    /// Sicredi e Sicoob calculam o DV do nosso número sobre dados do cedente
    /// (cooperativa/posto/beneficiário ou cooperativa/cliente), não apenas
    /// sobre os dígitos do nosso número. Sem esses dados o DV nunca era
    /// verificado; aqui ele é calculado quando o chamador fornece a base sem
    /// DV e conferido quando fornece o número completo — o mesmo contrato de
    /// <see cref="NossoNumeroBB"/> e do gerador Santander.
    /// </summary>
    private static string NossoNumeroCooperativa(string nn, Cedente cedente, bool sicredi)
    {
        var nome = sicredi ? "Sicredi" : "Sicoob";
        var dados = cedente.DadosCooperativa ?? throw new ArgumentException(
            $"{nome} exige DadosCooperativa no cedente para calcular/verificar o DV do nosso número.",
            "NossoNumero");

        if (sicredi)
        {
            return nn.Length switch
            {
                8 => nn + Sicredi.CalcularDvNossoNumero(
                    dados.Cooperativa, dados.Posto, dados.CodigoBeneficiario, nn)
                    .ToString(CultureInfo.InvariantCulture),
                9 when Sicredi.CalcularDvNossoNumero(
                    dados.Cooperativa, dados.Posto, dados.CodigoBeneficiario, nn[..8]) == nn[8] - '0' => nn,
                _ => throw new ArgumentException(
                    $"DV ou formato do nosso número {nome} inválido: esperado 8 dígitos + DV (9 no total).",
                    "NossoNumero"),
            };
        }

        return nn.Length switch
        {
            7 => nn + Sicoob.CalcularDvNossoNumero(
                dados.Cooperativa, dados.CodigoCliente, nn).ToString(CultureInfo.InvariantCulture),
            8 when Sicoob.CalcularDvNossoNumero(
                dados.Cooperativa, dados.CodigoCliente, nn[..7]) == nn[7] - '0' => nn,
            _ => throw new ArgumentException(
                $"DV ou formato do nosso número {nome} inválido: esperado 7 dígitos + DV (8 no total).",
                "NossoNumero"),
        };
    }

    /// <summary>
    /// BB (Particularidades CNAB 240, campo 13.3P): convênio de 4 ou 6 posições
    /// entra como prefixo e o DV é calculado pelo Anexo XI. Convênio de 7
    /// posições usa 17 dígitos sem DV.
    /// </summary>
    private static string NossoNumeroBB(Remessa240 remessa, string nn)
    {
        var convenio = SomenteDigitos(remessa.Convenio, "Convênio BB");
        return convenio.Length switch
        {
            4 when nn.Length == 7 => BancoDoBrasil.ComporNossoNumeroConvenio4(convenio, nn),
            4 when nn.Length == 12 => ConferirNossoNumeroBB(convenio, nn, 11),
            6 when nn.Length == 5 => BancoDoBrasil.ComporNossoNumeroConvenio6(convenio, nn),
            6 when nn.Length == 12 => ConferirNossoNumeroBB(convenio, nn, 11),
            7 when nn.Length == 10 => BancoDoBrasil.ComporNossoNumeroConvenio7(convenio, nn),
            7 when nn.Length == 17 && nn.StartsWith(convenio, StringComparison.Ordinal) => nn,
            _ => throw new ArgumentException(
                $"Nosso número BB '{nn}' não é compatível com o convênio '{convenio}' "
                    + "(4 posições + 7 sequenciais, 6 + 5, ou 7 + 10).", "NossoNumero"),
        };
    }

    private static string ConferirNossoNumeroBB(string convenio, string nn, int tamanhoBase)
    {
        if (!nn.StartsWith(convenio, StringComparison.Ordinal)
            || !string.Equals(nn[^1].ToString(), BancoDoBrasil.CalcularDvNossoNumero(nn[..tamanhoBase]), StringComparison.Ordinal))
        {
            throw new ArgumentException(
                $"DV ou prefixo do nosso número BB '{nn}' não confere com o convênio '{convenio}'.", "NossoNumero");
        }

        return nn;
    }

    private static string Validar(string nn, int tamanho, string banco, Action validarDv)
    {
        if (nn.Length != tamanho)
        {
            throw new ArgumentException(
                $"Nosso número {banco} deve ter {tamanho} dígitos; recebidos {nn.Length}.", "NossoNumero");
        }

        validarDv();
        return nn;
    }

    private static string SomenteDigitos(string valor, string nome)
    {
        var digitos = new string([.. valor.Where(char.IsAsciiDigit)]);
        if (digitos.Length == 0)
        {
            throw new ArgumentException($"{nome} deve conter apenas dígitos.", nome);
        }

        return digitos;
    }

    private static string Insercao(DocumentoFiscal documento, int tamanho) =>
        documento.Digitos.PadLeft(tamanho, '0');

    private static string DigitosSomente(string valor, int tamanho, string nome)
    {
        var digitos = new string([.. valor.Where(char.IsAsciiDigit)]);
        if (digitos.Length > tamanho)
        {
            throw new ArgumentException($"{nome} excede {tamanho} dígitos.", nome);
        }

        return digitos.PadLeft(tamanho, '0');
    }

    private static int inteiro(string valor, int tamanho, string nome)
    {
        var digitos = new string([.. valor.Where(char.IsAsciiDigit)]);
        if (digitos.Length == 0)
        {
            return 0;
        }

        if (digitos.Length > tamanho || !long.TryParse(digitos, NumberStyles.None, CultureInfo.InvariantCulture, out var numero)
            || numero > int.MaxValue)
        {
            throw new ArgumentException($"{nome} não cabe em {tamanho} dígitos.", nome);
        }

        return (int)numero;
    }

    private static long longo(string valor, int tamanho, string nome)
    {
        var digitos = new string([.. valor.Where(char.IsAsciiDigit)]);
        if (digitos.Length == 0)
        {
            return 0;
        }

        if (digitos.Length > tamanho || !long.TryParse(digitos, NumberStyles.None, CultureInfo.InvariantCulture, out var numero))
        {
            throw new ArgumentException($"{nome} não cabe em {tamanho} dígitos.", nome);
        }

        return numero;
    }

    private static int Quantidade(Dictionary<CarteiraCobranca240, (int Quantidade, decimal Valor)> map, CarteiraCobranca240 carteira) =>
        map.TryGetValue(carteira, out var valor) ? valor.Quantidade : 0;

    private static decimal Valor(Dictionary<CarteiraCobranca240, (int Quantidade, decimal Valor)> map, CarteiraCobranca240 carteira) =>
        map.TryGetValue(carteira, out var valor) ? valor.Valor : 0m;

    private static void ExigirDigitos(string valor, int minimo, int maximo, string campo)
    {
        if (string.IsNullOrWhiteSpace(valor))
        {
            throw new ArgumentException(
                $"Banco do Brasil exige {campo} para cobrança (Particularidades BB, convênio 9999999990014CCVVV).",
                campo);
        }

        if (valor.Length < minimo || valor.Length > maximo || !valor.All(char.IsAsciiDigit))
        {
            throw new ArgumentException(
                $"{campo} BB deve ter de {minimo} a {maximo} dígitos numéricos; recebido '{valor}'.",
                campo);
        }
    }

    /// <summary>
    /// G038 (posições 9-13): o sequencial do registro de detalhe no lote tem
    /// 5 dígitos, então um lote comporta no máximo 99999 segmentos de detalhe.
    /// Validado antes da escrita para não falhar no meio do arquivo.
    /// </summary>
    private static void ValidarLimiteDoLote(int numeroLote, long detalhes, string itens)
    {
        if (detalhes > LimiteDetalhesPorLote)
        {
            throw new ArgumentException(
                $"O lote {numeroLote} teria {detalhes} registros de detalhe; o sequencial do registro no lote "
                    + $"(G038, posições 9-13) comporta no máximo {LimiteDetalhesPorLote}. "
                    + $"Distribua os {itens} em mais lotes.",
                "remessa");
        }
    }

    /// <summary>Máximo de segmentos de detalhe por lote (G038, 5 dígitos).</summary>
    internal const int LimiteDetalhesPorLote = 99_999;

    private static void Validar(Remessa240 remessa)
    {
        if (remessa.NumeroSequencialArquivo is < 0 or > 999999)
        {
            throw new ArgumentOutOfRangeException(nameof(remessa), "NSA deve ter até 6 dígitos.");
        }

        remessa.Cedente.Conta.Validar();
        if (remessa.Banco.Codigo == 237 && remessa.LotesCobranca.Count > 0
            && remessa.CodigoProduto.Length == 0)
        {
            throw new ArgumentException("Bradesco exige o código do produto (3 posições) para cobrança.", nameof(remessa));
        }

        if (remessa.Banco.Codigo == 1 && remessa.LotesCobranca.Count > 0)
        {
            ExigirDigitos(remessa.Convenio, 1, 9, nameof(Remessa240.Convenio));
            ExigirDigitos(remessa.CarteiraBb, 2, 2, nameof(Remessa240.CarteiraBb));
            ExigirDigitos(remessa.VariacaoCarteiraBb, 3, 3, nameof(Remessa240.VariacaoCarteiraBb));
        }

        var registrosNoArquivo = 2L; // header e trailer de arquivo
        foreach (var lote in remessa.LotesCobranca)
        {
            if (lote.Titulos.Count == 0)
            {
                throw new InvalidOperationException("Lote de cobrança sem títulos.");
            }

            var detalhes = lote.Titulos.Sum(t => CalculadoraDeTotais.ExigeSegmentoR(t) ? 3L : 2L);
            ValidarLimiteDoLote(lote.Numero, detalhes, "títulos");
            registrosNoArquivo += detalhes + 2;
        }

        foreach (var lote in remessa.LotesPagamento)
        {
            var detalhes = lote.Pagamentos.Sum(p => (long)CalculadoraDeTotais.SegmentosDoPagamento(p));
            ValidarLimiteDoLote(lote.Numero, detalhes, "lançamentos");
            registrosNoArquivo += detalhes + 2;
        }

        // G056 (trailer de arquivo 24-29): quantidade de registros do arquivo
        // com 6 dígitos.
        if (registrosNoArquivo > 999_999)
        {
            throw new ArgumentException(
                $"A remessa teria {registrosNoArquivo} registros; o trailer de arquivo (G056, posições 24-29) "
                    + "comporta no máximo 999999. Divida os lotes em mais arquivos.",
                nameof(remessa));
        }

        foreach (var lote in remessa.LotesPagamento)
        {
            if (lote.Pagamentos.Count == 0)
            {
                throw new InvalidOperationException("Lote de pagamento sem lançamentos.");
            }

            // G029 (forma de lançamento) é do lote: um único valor para todos
            // os lançamentos. Misturar TED/Pix/boleto/tributo num mesmo lote
            // produziria um header que não descreve os detalhes.
            var formas = lote.Pagamentos
                .Select(p => remessa.Opcoes.MapaFormaLancamento[CalculadoraDeTotais.TipoEfetivo(p)])
                .Distinct()
                .ToArray();
            if (formas.Length > 1)
            {
                throw new ArgumentException(
                    $"Lote {lote.Numero} mistura formas de lançamento ({string.Join(", ", formas)}); "
                        + "crie um lote por forma ou por tipo de serviço.", nameof(remessa));
            }
        }
    }
}
