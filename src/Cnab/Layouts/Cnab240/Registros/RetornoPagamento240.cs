namespace Cnab.Layouts.Cnab240.Registros;

using Cnab.Arquivo;

/// <summary>
/// Segmento A lido no retorno de pagamentos (FEBRABAN V10.9, "Registro
/// Detalhe — Segmento A", campos 16.3A a 23.3A e 27.3A). Só os campos que o
/// retorno devolve para conciliação são declarados; as demais posições ficam
/// como lacunas. Ao contrário de <see cref="SegmentoA240"/> (remessa), as
/// datas são anuláveis: no retorno a data real (P003) e o valor real (P004)
/// só vêm preenchidos quando o lançamento foi confirmado.
/// </summary>
[RegistroCnab(Codigos240.TamanhoRegistro)]
public sealed record SegmentoARetorno240
{
    /// <summary>Código do banco, posições 1-3 (G001).</summary>
    [CampoCnab("Código do Banco", 1, 3, TipoCampo.Numerico)]
    public int Banco { get; init; }

    /// <summary>Lote de serviço, posições 4-7 (G002).</summary>
    [CampoCnab("Lote de Serviço", 4, 4, TipoCampo.Numerico)]
    public int Lote { get; init; }

    /// <summary>Número sequencial do registro no lote, posições 9-13 (G038).</summary>
    [CampoCnab("Número Sequencial do Registro no Lote", 9, 5, TipoCampo.Numerico)]
    public int Sequencial { get; init; }

    /// <summary>Código do segmento, posição 14 ("A").</summary>
    [CampoCnab("Código do Segmento", 14, 1, TipoCampo.Alfanumerico)]
    public string Segmento { get; init; } = "A";

    /// <summary>Nome do favorecido, posições 44-73.</summary>
    [CampoCnab("Nome do Favorecido", 44, 30, TipoCampo.Alfanumerico)]
    public string NomeFavorecido { get; init; } = string.Empty;

    /// <summary>Seu número: documento atribuído pela empresa, posições 74-93 (G064).</summary>
    [CampoCnab("Número do Documento da Empresa", 74, 20, TipoCampo.Alfanumerico)]
    public string SeuNumero { get; init; } = string.Empty;

    /// <summary>Data do pagamento informada na remessa, posições 94-101 (P009).</summary>
    [CampoCnab("Data do Pagamento", 94, 8, TipoCampo.DataDdMmAaaa)]
    public DateOnly? DataPagamento { get; init; }

    /// <summary>Valor do pagamento informado na remessa, posições 120-134 (P010).</summary>
    [CampoCnab("Valor do Pagamento", 120, 15, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal ValorPagamento { get; init; }

    /// <summary>Nosso número: documento atribuído pelo banco, posições 135-154 (G043).</summary>
    [CampoCnab("Número do Documento do Banco", 135, 20, TipoCampo.Alfanumerico)]
    public string NossoNumero { get; init; } = string.Empty;

    /// <summary>Data real da efetivação do pagamento, posições 155-162 (P003).</summary>
    [CampoCnab("Data Real da Efetivação", 155, 8, TipoCampo.DataDdMmAaaa)]
    public DateOnly? DataRealEfetivacao { get; init; }

    /// <summary>Valor real da efetivação do pagamento, posições 163-177 (P004).</summary>
    [CampoCnab("Valor Real da Efetivação", 163, 15, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal? ValorRealEfetivacao { get; init; }

    /// <summary>Códigos das ocorrências para retorno, posições 231-240 (G059).</summary>
    [CampoCnab("Ocorrências para Retorno", 231, 10, TipoCampo.Alfanumerico)]
    public string Ocorrencias { get; init; } = string.Empty;
}

/// <summary>
/// Segmento J lido no retorno de pagamentos de títulos de cobrança (FEBRABAN
/// V10.9, "Registro Detalhe — Segmento J", campos 08.3J a 21.3J).
/// </summary>
[RegistroCnab(Codigos240.TamanhoRegistro)]
public sealed record SegmentoJRetorno240
{
    /// <summary>Código do banco, posições 1-3 (G001).</summary>
    [CampoCnab("Código do Banco", 1, 3, TipoCampo.Numerico)]
    public int Banco { get; init; }

    /// <summary>Lote de serviço, posições 4-7 (G002).</summary>
    [CampoCnab("Lote de Serviço", 4, 4, TipoCampo.Numerico)]
    public int Lote { get; init; }

    /// <summary>Número sequencial do registro no lote, posições 9-13 (G038).</summary>
    [CampoCnab("Número Sequencial do Registro no Lote", 9, 5, TipoCampo.Numerico)]
    public int Sequencial { get; init; }

    /// <summary>Código do segmento, posição 14 ("J").</summary>
    [CampoCnab("Código do Segmento", 14, 1, TipoCampo.Alfanumerico)]
    public string Segmento { get; init; } = "J";

    /// <summary>Código de barras, posições 18-61.</summary>
    [CampoCnab("Código de Barras", 18, 44, TipoCampo.Alfanumerico)]
    public string CodigoBarras { get; init; } = string.Empty;

    /// <summary>Nome do beneficiário, posições 62-91.</summary>
    [CampoCnab("Nome do Beneficiário", 62, 30, TipoCampo.Alfanumerico)]
    public string NomeBeneficiario { get; init; } = string.Empty;

    /// <summary>Data do vencimento nominal, posições 92-99.</summary>
    [CampoCnab("Data de Vencimento", 92, 8, TipoCampo.DataDdMmAaaa)]
    public DateOnly? DataVencimento { get; init; }

    /// <summary>Valor nominal do título, posições 100-114.</summary>
    [CampoCnab("Valor do Título", 100, 15, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal ValorTitulo { get; init; }

    /// <summary>Valor do desconto + abatimento, posições 115-129.</summary>
    [CampoCnab("Desconto + Abatimento", 115, 15, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal DescontoAbatimento { get; init; }

    /// <summary>Valor da mora + multa, posições 130-144.</summary>
    [CampoCnab("Mora + Multa", 130, 15, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal MoraMulta { get; init; }

    /// <summary>Data do pagamento, posições 145-152 (P009).</summary>
    [CampoCnab("Data do Pagamento", 145, 8, TipoCampo.DataDdMmAaaa)]
    public DateOnly? DataPagamento { get; init; }

    /// <summary>Valor do pagamento, posições 153-167 (P010).</summary>
    [CampoCnab("Valor do Pagamento", 153, 15, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal ValorPagamento { get; init; }

    /// <summary>Seu número: documento atribuído pela empresa, posições 183-202 (G064).</summary>
    [CampoCnab("Número do Documento da Empresa", 183, 20, TipoCampo.Alfanumerico)]
    public string SeuNumero { get; init; } = string.Empty;

    /// <summary>Nosso número: documento atribuído pelo banco, posições 203-222 (G043).</summary>
    [CampoCnab("Número do Documento do Banco", 203, 20, TipoCampo.Alfanumerico)]
    public string NossoNumero { get; init; } = string.Empty;

    /// <summary>Códigos das ocorrências para retorno, posições 231-240 (G059).</summary>
    [CampoCnab("Ocorrências para Retorno", 231, 10, TipoCampo.Alfanumerico)]
    public string Ocorrencias { get; init; } = string.Empty;
}

/// <summary>
/// Segmento O lido no retorno de pagamentos de tributos e contas de consumo
/// com código de barras (FEBRABAN V10.9, "Registro Detalhe — Segmento O",
/// campos 05.3O a 16.3O).
/// </summary>
[RegistroCnab(Codigos240.TamanhoRegistro)]
public sealed record SegmentoORetorno240
{
    /// <summary>Código do banco, posições 1-3 (G001).</summary>
    [CampoCnab("Código do Banco", 1, 3, TipoCampo.Numerico)]
    public int Banco { get; init; }

    /// <summary>Lote de serviço, posições 4-7 (G002).</summary>
    [CampoCnab("Lote de Serviço", 4, 4, TipoCampo.Numerico)]
    public int Lote { get; init; }

    /// <summary>Número sequencial do registro no lote, posições 9-13 (G038).</summary>
    [CampoCnab("Número Sequencial do Registro no Lote", 9, 5, TipoCampo.Numerico)]
    public int Sequencial { get; init; }

    /// <summary>Código do segmento, posição 14 ("O").</summary>
    [CampoCnab("Código do Segmento", 14, 1, TipoCampo.Alfanumerico)]
    public string Segmento { get; init; } = "O";

    /// <summary>Código de barras, posições 18-61.</summary>
    [CampoCnab("Código de Barras", 18, 44, TipoCampo.Alfanumerico)]
    public string CodigoBarras { get; init; } = string.Empty;

    /// <summary>Nome da concessionária ou órgão público, posições 62-91.</summary>
    [CampoCnab("Nome da Concessionária", 62, 30, TipoCampo.Alfanumerico)]
    public string NomeConcessionaria { get; init; } = string.Empty;

    /// <summary>Data do vencimento nominal, posições 92-99.</summary>
    [CampoCnab("Data de Vencimento", 92, 8, TipoCampo.DataDdMmAaaa)]
    public DateOnly? DataVencimento { get; init; }

    /// <summary>Data do pagamento, posições 100-107 (P009).</summary>
    [CampoCnab("Data do Pagamento", 100, 8, TipoCampo.DataDdMmAaaa)]
    public DateOnly? DataPagamento { get; init; }

    /// <summary>Valor do pagamento, posições 108-122 (P010).</summary>
    [CampoCnab("Valor do Pagamento", 108, 15, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal ValorPagamento { get; init; }

    /// <summary>Seu número: documento atribuído pela empresa, posições 123-142 (G064).</summary>
    [CampoCnab("Número do Documento da Empresa", 123, 20, TipoCampo.Alfanumerico)]
    public string SeuNumero { get; init; } = string.Empty;

    /// <summary>Nosso número: documento atribuído pelo banco, posições 143-162 (G043).</summary>
    [CampoCnab("Número do Documento do Banco", 143, 20, TipoCampo.Alfanumerico)]
    public string NossoNumero { get; init; } = string.Empty;

    /// <summary>Códigos das ocorrências para retorno, posições 231-240 (G059).</summary>
    [CampoCnab("Ocorrências para Retorno", 231, 10, TipoCampo.Alfanumerico)]
    public string Ocorrencias { get; init; } = string.Empty;
}

/// <summary>
/// Segmento Z — autenticação do pagamento (FEBRABAN V10.9, "Registro Detalhe
/// Segmento Z — Autenticação do Pagamento", opcional, só no retorno). Único
/// por pagamento.
/// </summary>
[RegistroCnab(Codigos240.TamanhoRegistro)]
public sealed record SegmentoZ240
{
    /// <summary>Código do banco, posições 1-3 (G001).</summary>
    [CampoCnab("Código do Banco", 1, 3, TipoCampo.Numerico)]
    public int Banco { get; init; }

    /// <summary>Lote de serviço, posições 4-7 (G002).</summary>
    [CampoCnab("Lote de Serviço", 4, 4, TipoCampo.Numerico)]
    public int Lote { get; init; }

    /// <summary>Número sequencial do registro no lote, posições 9-13 (G038).</summary>
    [CampoCnab("Número Sequencial do Registro no Lote", 9, 5, TipoCampo.Numerico)]
    public int Sequencial { get; init; }

    /// <summary>Código do segmento, posição 14 ("Z").</summary>
    [CampoCnab("Código do Segmento", 14, 1, TipoCampo.Alfanumerico)]
    public string Segmento { get; init; } = "Z";

    /// <summary>Autenticação para atender a legislação, posições 15-78 (Z001).</summary>
    [CampoCnab("Autenticação para Atender Legislação", 15, 64, TipoCampo.Alfanumerico)]
    public string AutenticacaoLegislacao { get; init; } = string.Empty;

    /// <summary>Autenticação bancária / protocolo, posições 79-103 (Z002).</summary>
    [CampoCnab("Autenticação Bancária / Protocolo", 79, 25, TipoCampo.Alfanumerico)]
    public string AutenticacaoBancaria { get; init; } = string.Empty;

    /// <summary>Códigos das ocorrências para retorno, posições 231-240 (G059).</summary>
    [CampoCnab("Ocorrências para Retorno", 231, 10, TipoCampo.Alfanumerico)]
    public string Ocorrencias { get; init; } = string.Empty;
}
