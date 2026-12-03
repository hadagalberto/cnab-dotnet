namespace Cnab.Layouts.Cnab240.Registros;

using Cnab.Arquivo;

/// <summary>
/// Segmento T do retorno de cobrança do Itaú ("Cobrança Bancária — Layout de
/// Arquivos FEBRABAN 240", janeiro/2017, seção 3.2, página 14). Mantém o
/// tamanho e a maior parte das posições do FEBRABAN, mas reparte o bloco do
/// nosso número: carteira 38-40, nosso número 41-48 e DAC 49 (o FEBRABAN
/// V10.9 usa 38-57 para o nosso número e 58 para a carteira). Também: seu
/// número 59-68, nome do pagador 149-178 (30), erros 214-221 e código de
/// liquidação 222-223. O segmento U do Itaú (página 15) segue as posições do
/// FEBRABAN.
/// </summary>
[RegistroCnab(Codigos240.TamanhoRegistro)]
public sealed record SegmentoTItau240
{
    /// <summary>Código do banco, posições 1-3 ("341").</summary>
    [CampoCnab("Código do Banco", 1, 3, TipoCampo.Numerico)]
    public int Banco { get; init; }

    /// <summary>Lote de serviço, posições 4-7.</summary>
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

    /// <summary>Indicador de boleto DDA, posição 15 (nota 30).</summary>
    [CampoCnab("Boleto DDA", 15, 1, TipoCampo.Alfanumerico)]
    public string BoletoDda { get; init; } = string.Empty;

    /// <summary>Código de ocorrência, posições 16-17 (nota 22).</summary>
    [CampoCnab("Código de Ocorrência", 16, 2, TipoCampo.Numerico)]
    public int CodigoMovimento { get; init; }

    /// <summary>Complemento, posição 18 ("0").</summary>
    [CampoCnab("Complemento 18", 18, 1, TipoCampo.Filler)]
    public string Complemento18 { get; init; } = string.Empty;

    /// <summary>Agência mantenedora da conta, posições 19-22.</summary>
    [CampoCnab("Agência", 19, 4, TipoCampo.Numerico)]
    public int Agencia { get; init; }

    /// <summary>Complemento, posições 23-30 (zeros).</summary>
    [CampoCnab("Complemento 23-30", 23, 8, TipoCampo.Filler)]
    public string Complemento23A30 { get; init; } = string.Empty;

    /// <summary>Conta corrente da empresa, posições 31-35.</summary>
    [CampoCnab("Conta", 31, 5, TipoCampo.Numerico)]
    public long Conta { get; init; }

    /// <summary>Complemento, posição 36 (zero).</summary>
    [CampoCnab("Complemento 36", 36, 1, TipoCampo.Filler)]
    public string Complemento36 { get; init; } = string.Empty;

    /// <summary>DAC de auto-conferência agência/conta, posição 37.</summary>
    [CampoCnab("DAC Agência/Conta", 37, 1, TipoCampo.Alfanumerico)]
    public string DacAgenciaConta { get; init; } = string.Empty;

    /// <summary>Número da carteira no banco, posições 38-40 (nota 5).</summary>
    [CampoCnab("Carteira", 38, 3, TipoCampo.Numerico)]
    public int Carteira { get; init; }

    /// <summary>Nosso número, posições 41-48 (nota 6).</summary>
    [CampoCnab("Nosso Número", 41, 8, TipoCampo.Alfanumerico)]
    public string NossoNumero { get; init; } = string.Empty;

    /// <summary>DAC do nosso número, posição 49.</summary>
    [CampoCnab("DAC Nosso Número", 49, 1, TipoCampo.Alfanumerico)]
    public string DacNossoNumero { get; init; } = string.Empty;

    /// <summary>Complemento, posições 50-58 (brancos e zero).</summary>
    [CampoCnab("Complemento 50-58", 50, 9, TipoCampo.Filler)]
    public string Complemento50A58 { get; init; } = string.Empty;

    /// <summary>Número do documento de cobrança (seu número), posições 59-68.</summary>
    [CampoCnab("Seu Número", 59, 10, TipoCampo.Alfanumerico)]
    public string SeuNumero { get; init; } = string.Empty;

    /// <summary>Complemento, posições 69-73 (brancos).</summary>
    [CampoCnab("Complemento 69-73", 69, 5, TipoCampo.Filler)]
    public string Complemento69A73 { get; init; } = string.Empty;

    /// <summary>Data de vencimento (DDMMAAAA), posições 74-81.</summary>
    [CampoCnab("Data de Vencimento", 74, 8, TipoCampo.DataDdMmAaaa)]
    public DateOnly? DataVencimento { get; init; }

    /// <summary>Valor nominal do título, posições 82-96 (2 decimais).</summary>
    [CampoCnab("Valor Nominal", 82, 15, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal Valor { get; init; }

    /// <summary>Complemento, posições 97-99 (zeros).</summary>
    [CampoCnab("Complemento 97-99", 97, 3, TipoCampo.Filler)]
    public string Complemento97A99 { get; init; } = string.Empty;

    /// <summary>Agência cobradora, de liquidação ou baixa, posições 100-104 (nota 10).</summary>
    [CampoCnab("Agência Cobradora", 100, 5, TipoCampo.Numerico)]
    public int AgenciaCobradora { get; init; }

    /// <summary>DAC da agência cobradora, posição 105.</summary>
    [CampoCnab("DAC Agência Cobradora", 105, 1, TipoCampo.Alfanumerico)]
    public string DvAgenciaCobradora { get; init; } = string.Empty;

    /// <summary>Identificação do título na empresa, posições 106-130 (nota 17).</summary>
    [CampoCnab("Uso da Empresa", 106, 25, TipoCampo.Alfanumerico)]
    public string IdentificacaoTituloEmpresa { get; init; } = string.Empty;

    /// <summary>Complemento, posições 131-132 (zeros).</summary>
    [CampoCnab("Complemento 131-132", 131, 2, TipoCampo.Filler)]
    public string Complemento131A132 { get; init; } = string.Empty;

    /// <summary>Tipo de inscrição do pagador, posição 133 (1 = CPF, 2 = CNPJ).</summary>
    [CampoCnab("Tipo de Inscrição do Pagador", 133, 1, TipoCampo.Numerico)]
    public int TipoInscricaoPagador { get; init; }

    /// <summary>Número de inscrição do pagador, posições 134-148.</summary>
    [CampoCnab("Número de Inscrição do Pagador", 134, 15, TipoCampo.Alfanumerico)]
    public string NumeroInscricaoPagador { get; init; } = string.Empty;

    /// <summary>Nome do pagador, posições 149-178 (30).</summary>
    [CampoCnab("Nome do Pagador", 149, 30, TipoCampo.Alfanumerico)]
    public string NomePagador { get; init; } = string.Empty;

    /// <summary>Complemento, posições 179-198 (brancos e zeros).</summary>
    [CampoCnab("Complemento 179-198", 179, 20, TipoCampo.Filler)]
    public string Complemento179A198 { get; init; } = string.Empty;

    /// <summary>Tarifas/custas, posições 199-213 (2 decimais).</summary>
    [CampoCnab("Tarifas/Custas", 199, 15, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal ValorTarifa { get; init; }

    /// <summary>Erros (registros rejeitados), posições 214-221 (nota 23).</summary>
    [CampoCnab("Erros", 214, 8, TipoCampo.Alfanumerico)]
    public string Erros { get; init; } = string.Empty;

    /// <summary>Código de liquidação (meio de liquidação), posições 222-223 (nota 29).</summary>
    [CampoCnab("Código de Liquidação", 222, 2, TipoCampo.Alfanumerico)]
    public string CodigoLiquidacao { get; init; } = string.Empty;

    /// <summary>Complemento, posições 224-240 (brancos).</summary>
    [CampoCnab("Complemento 224-240", 224, 17, TipoCampo.Filler)]
    public string Complemento224A240 { get; init; } = string.Empty;
}
