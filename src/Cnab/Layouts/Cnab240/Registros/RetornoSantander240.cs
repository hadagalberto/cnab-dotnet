namespace Cnab.Layouts.Cnab240.Registros;

using Cnab.Arquivo;

/// <summary>
/// Header de arquivo do retorno de cobrança do Santander no layout próprio
/// "Layout Cobrança H7815 — CNAB 240 Posições", versão 6 (fevereiro/2023),
/// página 15, "Registro Header do Arquivo Retorno". Difere do FEBRABAN: 9-16
/// reservado, tipo de inscrição na posição 17, inscrição com 15 posições
/// (18-32) e agência/conta de 4/9 posições (33-47). O Santander também
/// publica o layout FEBRABAN puro (H7817), cujo header segue o padrão; os dois
/// se distinguem pela posição 17 (tipo de inscrição aqui, branco no FEBRABAN).
/// </summary>
[RegistroCnab(Codigos240.TamanhoRegistro)]
public sealed record HeaderArquivoRetornoSantander240
{
    /// <summary>Código do banco na compensação, posições 1-3 ("033").</summary>
    [CampoCnab("Código do Banco", 1, 3, TipoCampo.Numerico)]
    public int Banco { get; init; }

    /// <summary>Lote de serviço, posições 4-7 ("0000").</summary>
    [CampoCnab("Lote de Serviço", 4, 4, TipoCampo.Numerico)]
    public int Lote { get; init; }

    /// <summary>Tipo de registro, posição 8 ("0").</summary>
    [CampoCnab("Tipo de Registro", 8, 1, TipoCampo.Numerico)]
    public int TipoRegistro { get; init; }

    /// <summary>Reservado (uso do banco), posições 9-16, brancos.</summary>
    [CampoCnab("Reservado 9-16", 9, 8, TipoCampo.Filler)]
    public string Reservado9A16 { get; init; } = string.Empty;

    /// <summary>Tipo de inscrição da empresa, posição 17 (1 = CPF, 2 = CNPJ).</summary>
    [CampoCnab("Tipo de Inscrição da Empresa", 17, 1, TipoCampo.Numerico)]
    public int TipoInscricaoEmpresa { get; init; }

    /// <summary>Número de inscrição da empresa (15), posições 18-32.</summary>
    [CampoCnab("Número de Inscrição da Empresa", 18, 15, TipoCampo.Alfanumerico)]
    public string NumeroInscricaoEmpresa { get; init; } = string.Empty;

    /// <summary>Agência do beneficiário (4), posições 33-36.</summary>
    [CampoCnab("Agência do Beneficiário", 33, 4, TipoCampo.Numerico)]
    public int Agencia { get; init; }

    /// <summary>Dígito da agência, posição 37.</summary>
    [CampoCnab("Dígito da Agência", 37, 1, TipoCampo.Alfanumerico)]
    public string DvAgencia { get; init; } = string.Empty;

    /// <summary>Número da conta corrente (9), posições 38-46.</summary>
    [CampoCnab("Número da Conta Corrente", 38, 9, TipoCampo.Numerico)]
    public long Conta { get; init; }

    /// <summary>Dígito verificador da conta, posição 47.</summary>
    [CampoCnab("Dígito da Conta", 47, 1, TipoCampo.Alfanumerico)]
    public string DvConta { get; init; } = string.Empty;

    /// <summary>Reservado, posições 48-52, brancos.</summary>
    [CampoCnab("Reservado 48-52", 48, 5, TipoCampo.Filler)]
    public string Reservado48A52 { get; init; } = string.Empty;

    /// <summary>Código do beneficiário (9), posições 53-61.</summary>
    [CampoCnab("Código do Beneficiário", 53, 9, TipoCampo.Alfanumerico)]
    public string CodigoBeneficiario { get; init; } = string.Empty;

    /// <summary>Reservado, posições 62-72, brancos.</summary>
    [CampoCnab("Reservado 62-72", 62, 11, TipoCampo.Filler)]
    public string Reservado62A72 { get; init; } = string.Empty;

    /// <summary>Nome da empresa, posições 73-102.</summary>
    [CampoCnab("Nome da Empresa", 73, 30, TipoCampo.Alfanumerico)]
    public string NomeEmpresa { get; init; } = string.Empty;

    /// <summary>Nome do banco, posições 103-132 ("BANCO SANTANDER").</summary>
    [CampoCnab("Nome do Banco", 103, 30, TipoCampo.Alfanumerico)]
    public string NomeBanco { get; init; } = string.Empty;

    /// <summary>Reservado, posições 133-142, brancos.</summary>
    [CampoCnab("Reservado 133-142", 133, 10, TipoCampo.Filler)]
    public string Reservado133A142 { get; init; } = string.Empty;

    /// <summary>Código remessa/retorno, posição 143 ("2" = retorno).</summary>
    [CampoCnab("Código Remessa/Retorno", 143, 1, TipoCampo.Numerico)]
    public int CodigoRemessaRetorno { get; init; }

    /// <summary>Data de geração do arquivo (DDMMAAAA), posições 144-151.</summary>
    [CampoCnab("Data de Geração", 144, 8, TipoCampo.DataDdMmAaaa)]
    public DateOnly DataGeracao { get; init; }

    /// <summary>Reservado, posições 152-157, brancos.</summary>
    [CampoCnab("Reservado 152-157", 152, 6, TipoCampo.Filler)]
    public string Reservado152A157 { get; init; } = string.Empty;

    /// <summary>Número sequencial do arquivo, posições 158-163.</summary>
    [CampoCnab("Número Sequencial do Arquivo", 158, 6, TipoCampo.Numerico)]
    public int NumeroSequencialArquivo { get; init; }

    /// <summary>Versão do layout do arquivo, posições 164-166 ("040").</summary>
    [CampoCnab("Versão do Layout do Arquivo", 164, 3, TipoCampo.Numerico)]
    public int VersaoLayout { get; init; }

    /// <summary>Reservado, posições 167-240, brancos.</summary>
    [CampoCnab("Reservado 167-240", 167, 74, TipoCampo.Filler)]
    public string Reservado167A240 { get; init; } = string.Empty;
}

/// <summary>
/// Header de lote do retorno de cobrança do Santander (H7815 v6, página 15,
/// "Registro Header do Lote Retorno").
/// </summary>
[RegistroCnab(Codigos240.TamanhoRegistro)]
public sealed record HeaderLoteRetornoSantander240
{
    /// <summary>Código do banco, posições 1-3.</summary>
    [CampoCnab("Código do Banco", 1, 3, TipoCampo.Numerico)]
    public int Banco { get; init; }

    /// <summary>Número do lote retorno, posições 4-7.</summary>
    [CampoCnab("Lote de Serviço", 4, 4, TipoCampo.Numerico)]
    public int Lote { get; init; }

    /// <summary>Tipo de registro, posição 8 ("1").</summary>
    [CampoCnab("Tipo de Registro", 8, 1, TipoCampo.Numerico)]
    public int TipoRegistro { get; init; }

    /// <summary>Tipo de operação, posição 9 ("T").</summary>
    [CampoCnab("Tipo de Operação", 9, 1, TipoCampo.Alfanumerico)]
    public string TipoOperacao { get; init; } = string.Empty;

    /// <summary>Tipo de serviço, posições 10-11 ("01").</summary>
    [CampoCnab("Tipo de Serviço", 10, 2, TipoCampo.Numerico)]
    public int TipoServico { get; init; }

    /// <summary>Reservado, posições 12-13, brancos.</summary>
    [CampoCnab("Reservado 12-13", 12, 2, TipoCampo.Filler)]
    public string Reservado12A13 { get; init; } = string.Empty;

    /// <summary>Versão do layout do lote, posições 14-16 ("040").</summary>
    [CampoCnab("Versão do Layout do Lote", 14, 3, TipoCampo.Numerico)]
    public int VersaoLayoutLote { get; init; }

    /// <summary>Reservado, posição 17, branco.</summary>
    [CampoCnab("Reservado 17", 17, 1, TipoCampo.Filler)]
    public string Reservado17 { get; init; } = string.Empty;

    /// <summary>Tipo de inscrição da empresa, posição 18.</summary>
    [CampoCnab("Tipo de Inscrição da Empresa", 18, 1, TipoCampo.Numerico)]
    public int TipoInscricaoEmpresa { get; init; }

    /// <summary>Número de inscrição da empresa (15), posições 19-33.</summary>
    [CampoCnab("Número de Inscrição da Empresa", 19, 15, TipoCampo.Alfanumerico)]
    public string NumeroInscricaoEmpresa { get; init; } = string.Empty;

    /// <summary>Código do beneficiário (9), posições 34-42.</summary>
    [CampoCnab("Código do Beneficiário", 34, 9, TipoCampo.Alfanumerico)]
    public string CodigoBeneficiario { get; init; } = string.Empty;

    /// <summary>Reservado, posições 43-53.</summary>
    [CampoCnab("Reservado 43-53", 43, 11, TipoCampo.Filler)]
    public string Reservado43A53 { get; init; } = string.Empty;

    /// <summary>Agência do beneficiário (4), posições 54-57.</summary>
    [CampoCnab("Agência do Beneficiário", 54, 4, TipoCampo.Numerico)]
    public int Agencia { get; init; }

    /// <summary>Dígito da agência, posição 58.</summary>
    [CampoCnab("Dígito da Agência", 58, 1, TipoCampo.Alfanumerico)]
    public string DvAgencia { get; init; } = string.Empty;

    /// <summary>Número da conta do beneficiário (9), posições 59-67.</summary>
    [CampoCnab("Número da Conta", 59, 9, TipoCampo.Numerico)]
    public long Conta { get; init; }

    /// <summary>Dígito verificador da conta, posição 68.</summary>
    [CampoCnab("Dígito da Conta", 68, 1, TipoCampo.Alfanumerico)]
    public string DvConta { get; init; } = string.Empty;

    /// <summary>Reservado, posições 69-73.</summary>
    [CampoCnab("Reservado 69-73", 69, 5, TipoCampo.Filler)]
    public string Reservado69A73 { get; init; } = string.Empty;

    /// <summary>Nome da empresa, posições 74-103.</summary>
    [CampoCnab("Nome da Empresa", 74, 30, TipoCampo.Alfanumerico)]
    public string NomeEmpresa { get; init; } = string.Empty;

    /// <summary>Reservado, posições 104-183.</summary>
    [CampoCnab("Reservado 104-183", 104, 80, TipoCampo.Filler)]
    public string Reservado104A183 { get; init; } = string.Empty;

    /// <summary>Número do retorno, posições 184-191.</summary>
    [CampoCnab("Número do Retorno", 184, 8, TipoCampo.Numerico)]
    public long NumeroRetorno { get; init; }

    /// <summary>Data da gravação (DDMMAAAA), posições 192-199.</summary>
    [CampoCnab("Data da Gravação", 192, 8, TipoCampo.DataDdMmAaaa)]
    public DateOnly DataGravacao { get; init; }

    /// <summary>Reservado, posições 200-240.</summary>
    [CampoCnab("Reservado 200-240", 200, 41, TipoCampo.Filler)]
    public string Reservado200A240 { get; init; } = string.Empty;
}

/// <summary>
/// Segmento T do retorno de cobrança do Santander (H7815 v6, página 16,
/// "Registro Detalhe — Segmento T Retorno"). Posições diferentes do FEBRABAN:
/// agência 18-21, conta 23-31, nosso número 41-53 (13, com DV), carteira 54,
/// seu número 55-69, vencimento 70-77, valor 78-92, tarifa 194-208 e motivos
/// 209-218. O segmento U do H7815 (página 17) segue as posições FEBRABAN.
/// </summary>
[RegistroCnab(Codigos240.TamanhoRegistro)]
public sealed record SegmentoTSantander240
{
    /// <summary>Código do banco, posições 1-3.</summary>
    [CampoCnab("Código do Banco", 1, 3, TipoCampo.Numerico)]
    public int Banco { get; init; }

    /// <summary>Número do lote retorno, posições 4-7.</summary>
    [CampoCnab("Lote de Serviço", 4, 4, TipoCampo.Numerico)]
    public int Lote { get; init; }

    /// <summary>Tipo de registro, posição 8 ("3").</summary>
    [CampoCnab("Tipo de Registro", 8, 1, TipoCampo.Numerico)]
    public int TipoRegistro { get; init; }

    /// <summary>Número sequencial do registro no lote, posições 9-13.</summary>
    [CampoCnab("Número Sequencial do Registro no Lote", 9, 5, TipoCampo.Numerico)]
    public int Sequencial { get; init; }

    /// <summary>Código do segmento, posição 14 ("T").</summary>
    [CampoCnab("Código do Segmento", 14, 1, TipoCampo.Alfanumerico)]
    public string Segmento { get; init; } = "T";

    /// <summary>Reservado, posição 15, branco.</summary>
    [CampoCnab("Reservado 15", 15, 1, TipoCampo.Filler)]
    public string Reservado15 { get; init; } = string.Empty;

    /// <summary>Código de movimento (ocorrência), posições 16-17 (nota 41).</summary>
    [CampoCnab("Código de Movimento", 16, 2, TipoCampo.Numerico)]
    public int CodigoMovimento { get; init; }

    /// <summary>Agência do beneficiário (4), posições 18-21.</summary>
    [CampoCnab("Agência do Beneficiário", 18, 4, TipoCampo.Numerico)]
    public int Agencia { get; init; }

    /// <summary>Dígito da agência, posição 22.</summary>
    [CampoCnab("Dígito da Agência", 22, 1, TipoCampo.Alfanumerico)]
    public string DvAgencia { get; init; } = string.Empty;

    /// <summary>Número da conta corrente (9), posições 23-31.</summary>
    [CampoCnab("Número da Conta Corrente", 23, 9, TipoCampo.Numerico)]
    public long Conta { get; init; }

    /// <summary>Dígito verificador da conta, posição 32.</summary>
    [CampoCnab("Dígito da Conta", 32, 1, TipoCampo.Alfanumerico)]
    public string DvConta { get; init; } = string.Empty;

    /// <summary>Reservado, posições 33-40, brancos.</summary>
    [CampoCnab("Reservado 33-40", 33, 8, TipoCampo.Filler)]
    public string Reservado33A40 { get; init; } = string.Empty;

    /// <summary>Nosso número (13, com DV), posições 41-53 (nota 15).</summary>
    [CampoCnab("Nosso Número", 41, 13, TipoCampo.Alfanumerico)]
    public string NossoNumero { get; init; } = string.Empty;

    /// <summary>Código da carteira, posição 54 (nota 5).</summary>
    [CampoCnab("Código da Carteira", 54, 1, TipoCampo.Alfanumerico)]
    public string Carteira { get; init; } = string.Empty;

    /// <summary>Seu número (nº do documento de cobrança), posições 55-69.</summary>
    [CampoCnab("Seu Número", 55, 15, TipoCampo.Alfanumerico)]
    public string SeuNumero { get; init; } = string.Empty;

    /// <summary>Data do vencimento do boleto (DDMMAAAA), posições 70-77.</summary>
    [CampoCnab("Data de Vencimento", 70, 8, TipoCampo.DataDdMmAaaa)]
    public DateOnly? DataVencimento { get; init; }

    /// <summary>Valor nominal do boleto, posições 78-92 (2 decimais).</summary>
    [CampoCnab("Valor Nominal", 78, 15, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal Valor { get; init; }

    /// <summary>Banco cobrador/recebedor, posições 93-95.</summary>
    [CampoCnab("Banco Cobrador/Recebedor", 93, 3, TipoCampo.Numerico)]
    public int BancoCobrador { get; init; }

    /// <summary>Agência cobradora/recebedora, posições 96-99.</summary>
    [CampoCnab("Agência Cobradora/Recebedora", 96, 4, TipoCampo.Numerico)]
    public int AgenciaCobradora { get; init; }

    /// <summary>Dígito da agência, posição 100.</summary>
    [CampoCnab("Dígito da Agência Cobradora", 100, 1, TipoCampo.Alfanumerico)]
    public string DvAgenciaCobradora { get; init; } = string.Empty;

    /// <summary>Identificação do boleto na empresa, posições 101-125.</summary>
    [CampoCnab("Identificação do Boleto na Empresa", 101, 25, TipoCampo.Alfanumerico)]
    public string IdentificacaoTituloEmpresa { get; init; } = string.Empty;

    /// <summary>Código da moeda, posições 126-127.</summary>
    [CampoCnab("Código da Moeda", 126, 2, TipoCampo.Numerico)]
    public int CodigoMoeda { get; init; }

    /// <summary>Tipo de inscrição do pagador, posição 128 (1 = CPF, 2 = CNPJ).</summary>
    [CampoCnab("Tipo de Inscrição do Pagador", 128, 1, TipoCampo.Numerico)]
    public int TipoInscricaoPagador { get; init; }

    /// <summary>Número de inscrição do pagador (15), posições 129-143.</summary>
    [CampoCnab("Número de Inscrição do Pagador", 129, 15, TipoCampo.Alfanumerico)]
    public string NumeroInscricaoPagador { get; init; } = string.Empty;

    /// <summary>Nome do pagador, posições 144-183.</summary>
    [CampoCnab("Nome do Pagador", 144, 40, TipoCampo.Alfanumerico)]
    public string NomePagador { get; init; } = string.Empty;

    /// <summary>Conta cobrança, posições 184-193.</summary>
    [CampoCnab("Conta Cobrança", 184, 10, TipoCampo.Alfanumerico)]
    public string ContaCobranca { get; init; } = string.Empty;

    /// <summary>Valor da tarifa/custas, posições 194-208 (2 decimais).</summary>
    [CampoCnab("Valor da Tarifa/Custas", 194, 15, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal ValorTarifa { get; init; }

    /// <summary>
    /// Identificação para rejeições, tarifas, custas, liquidações, baixas e Pix,
    /// posições 209-218 (até 5 códigos de 2 dígitos; notas 40-A/40-C).
    /// </summary>
    [CampoCnab("Motivos da Ocorrência", 209, 10, TipoCampo.Alfanumerico)]
    public string MotivoOcorrencia { get; init; } = string.Empty;

    /// <summary>Reservado, posições 219-240.</summary>
    [CampoCnab("Reservado 219-240", 219, 22, TipoCampo.Filler)]
    public string Reservado219A240 { get; init; } = string.Empty;
}
