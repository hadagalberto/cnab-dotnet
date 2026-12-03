namespace Cnab.Layouts.Cnab240;

using Cnab.Layouts.Cnab240.Registros;

/// <summary>Forma do pagamento, pelo segmento que o descreve no retorno.</summary>
public enum TipoPagamentoRetorno240
{
    /// <summary>Crédito em conta, DOC, TED ou Pix (segmento A).</summary>
    Credito,

    /// <summary>Pagamento de título de cobrança — boleto (segmento J).</summary>
    Titulo,

    /// <summary>Tributo ou conta de consumo com código de barras (segmento O).</summary>
    Tributo,
}

/// <summary>
/// Resultado tipado de um pagamento no retorno CNAB 240 (FEBRABAN V10.9,
/// segmentos A, J ou O, mais o segmento Z de autenticação quando o banco o
/// envia). Feito para conciliação: quem pagou o quê, quanto, quando e com
/// qual autenticação.
/// </summary>
public sealed record PagamentoRetorno240
{
    /// <summary>Forma do pagamento (segmento A, J ou O).</summary>
    public required TipoPagamentoRetorno240 Tipo { get; init; }

    /// <summary>Seu número: documento atribuído pela empresa (G064).</summary>
    public required string SeuNumero { get; init; }

    /// <summary>Nosso número: documento atribuído pelo banco (G043).</summary>
    public required string NossoNumero { get; init; }

    /// <summary>Favorecido (A), beneficiário (J) ou concessionária/órgão (O).</summary>
    public required string Favorecido { get; init; }

    /// <summary>
    /// Valor do pagamento informado pela empresa: A 120-134, J 153-167,
    /// O 108-122 (P010).
    /// </summary>
    public required decimal ValorPrevisto { get; init; }

    /// <summary>
    /// Valor efetivamente pago. No segmento A é o "valor real da efetivação"
    /// (163-177, P004), que o banco só preenche ao confirmar o lançamento. Os
    /// segmentos J e O não têm campo separado: o valor do pagamento é
    /// devolvido aqui somente quando as ocorrências trazem "00" (crédito ou
    /// débito efetivado, G059). Nulo quando o pagamento não foi efetivado.
    /// </summary>
    public decimal? ValorReal { get; init; }

    /// <summary>Data do pagamento informada pela empresa (P009).</summary>
    public DateOnly? DataPrevista { get; init; }

    /// <summary>
    /// Data da efetivação. Segmento A: data real (155-162, P003). Segmentos
    /// J e O: a data do pagamento, somente com a ocorrência "00". Nulo quando
    /// o pagamento não foi efetivado.
    /// </summary>
    public DateOnly? DataEfetivacao { get; init; }

    /// <summary>True quando as ocorrências trazem "00" (crédito ou débito efetivado, G059).</summary>
    public bool Efetivado { get; init; }

    /// <summary>
    /// Autenticação bancária / protocolo do segmento Z (79-103, Z002), quando o
    /// banco envia o segmento Z depois do pagamento.
    /// </summary>
    public string? Autenticacao { get; init; }

    /// <summary>Autenticação para atender a legislação, segmento Z 15-78 (Z001).</summary>
    public string? AutenticacaoLegislacao { get; init; }

    /// <summary>Ocorrências do pagamento (231-240, G059).</summary>
    public IReadOnlyList<OcorrenciaRetorno> Ocorrencias { get; init; } = [];

    /// <summary>Segmento A lido, quando <see cref="Tipo"/> é <see cref="TipoPagamentoRetorno240.Credito"/>.</summary>
    public SegmentoARetorno240? SegmentoA { get; init; }

    /// <summary>Segmento J lido, quando <see cref="Tipo"/> é <see cref="TipoPagamentoRetorno240.Titulo"/>.</summary>
    public SegmentoJRetorno240? SegmentoJ { get; init; }

    /// <summary>Segmento O lido, quando <see cref="Tipo"/> é <see cref="TipoPagamentoRetorno240.Tributo"/>.</summary>
    public SegmentoORetorno240? SegmentoO { get; init; }

    /// <summary>Segmento Z lido, quando o banco o enviou.</summary>
    public SegmentoZ240? SegmentoZ { get; init; }
}
