namespace Cnab.Layouts.Cnab400.Registros;

using Cnab.Arquivo;

// Banco do Brasil, "Cobrança BB — Layout de Arquivo Remessa CNAB400 —
// Manual Técnico — Convênios com numeração acima de 1.000.000", versão
// março/2018 (CBR641). Seção 3, "Títulos em Cobrança — Arquivo-Remessa".

/// <summary>Header de remessa CNAB 400 do Banco do Brasil (registro 0, campos 01.0-19.0).</summary>
[RegistroCnab(Codigos400.TamanhoRegistro)]
public sealed record HeaderRemessaBancoDoBrasil400
{
    /// <summary>Identificação do registro header, posição 1: "0".</summary>
    [CampoCnab("Identificação do Registro", 1, 1, TipoCampo.Numerico)]
    public int IdentificacaoRegistro { get; init; }

    /// <summary>Tipo de operação, posição 2: "1".</summary>
    [CampoCnab("Tipo de Operação", 2, 1, TipoCampo.Numerico)]
    public int TipoOperacao { get; init; } = 1;

    /// <summary>Tipo de operação por extenso, posições 3-9: "REMESSA" ou "TESTE" (nota 01).</summary>
    [CampoCnab("Tipo de Operação por Extenso", 3, 7, TipoCampo.Alfanumerico)]
    public string TipoOperacaoExtenso { get; init; } = Codigos400.LiteralRemessa;

    /// <summary>Tipo de serviço, posições 10-11: "01".</summary>
    [CampoCnab("Tipo de Serviço", 10, 2, TipoCampo.Numerico)]
    public int TipoServico { get; init; } = 1;

    /// <summary>Tipo de serviço por extenso, posições 12-19: "COBRANCA".</summary>
    [CampoCnab("Tipo de Serviço por Extenso", 12, 8, TipoCampo.Alfanumerico)]
    public string TipoServicoExtenso { get; init; } = Codigos400.LiteralCobranca;

    /// <summary>Complemento, posições 20-26, brancos.</summary>
    [CampoCnab("Complemento 20-26", 20, 7, TipoCampo.Filler)]
    public string Complemento20A26 { get; init; } = string.Empty;

    /// <summary>Prefixo da agência do convênio líder, posições 27-30 (nota 02).</summary>
    [CampoCnab("Prefixo da Agência", 27, 4, TipoCampo.Numerico)]
    public int Agencia { get; init; }

    /// <summary>DV do prefixo da agência, posição 31 (nota 02).</summary>
    [CampoCnab("DV do Prefixo da Agência", 31, 1, TipoCampo.Alfanumerico)]
    public string DvAgencia { get; init; } = string.Empty;

    /// <summary>Conta corrente do convênio líder, posições 32-39 (nota 02).</summary>
    [CampoCnab("Número da Conta Corrente", 32, 8, TipoCampo.Numerico)]
    public long Conta { get; init; }

    /// <summary>DV da conta corrente, posição 40 (nota 02).</summary>
    [CampoCnab("DV da Conta Corrente", 40, 1, TipoCampo.Alfanumerico)]
    public string DvConta { get; init; } = string.Empty;

    /// <summary>Complemento, posições 41-46: "000000".</summary>
    [CampoCnab("Complemento 41-46", 41, 6, TipoCampo.Filler, ConteudoFiller = "0")]
    public string Complemento41A46 { get; init; } = string.Empty;

    /// <summary>Nome do beneficiário, posições 47-76.</summary>
    [CampoCnab("Nome do Beneficiário", 47, 30, TipoCampo.Alfanumerico)]
    public string NomeBeneficiario { get; init; } = string.Empty;

    /// <summary>Posições 77-94: "001BANCODOBRASIL".</summary>
    [CampoCnab("Banco", 77, 18, TipoCampo.Alfanumerico)]
    public string Banco { get; init; } = "001BANCODOBRASIL";

    /// <summary>Data da gravação, posições 95-100 (DDMMAA, nota 21).</summary>
    [CampoCnab("Data da Gravação", 95, 6, TipoCampo.DataDdMmAa)]
    public DateOnly DataGravacao { get; init; }

    /// <summary>Sequencial da remessa, posições 101-107 (nota 03).</summary>
    [CampoCnab("Sequencial da Remessa", 101, 7, TipoCampo.Numerico)]
    public int SequencialRemessa { get; init; }

    /// <summary>Complemento, posições 108-129, brancos.</summary>
    [CampoCnab("Complemento 108-129", 108, 22, TipoCampo.Filler)]
    public string Complemento108A129 { get; init; } = string.Empty;

    /// <summary>Número do convênio líder (7 dígitos), posições 130-136 (nota 04).</summary>
    [CampoCnab("Número do Convênio Líder", 130, 7, TipoCampo.Numerico)]
    public int ConvenioLider { get; init; }

    /// <summary>Complemento, posições 137-394, brancos.</summary>
    [CampoCnab("Complemento 137-394", 137, 258, TipoCampo.Filler)]
    public string Complemento137A394 { get; init; } = string.Empty;

    /// <summary>Sequencial do registro, posições 395-400: "000001".</summary>
    [CampoCnab("Sequencial do Registro", 395, 6, TipoCampo.Numerico)]
    public int NumeroSequencial { get; init; } = 1;
}

/// <summary>Registro detalhe de remessa CNAB 400 do Banco do Brasil (tipo 7, campos 01.7-50.7).</summary>
[RegistroCnab(Codigos400.TamanhoRegistro)]
public sealed record DetalheRemessaBancoDoBrasil400
{
    /// <summary>Identificação do registro detalhe, posição 1: "7" (nota 22).</summary>
    [CampoCnab("Identificação do Registro Detalhe", 1, 1, TipoCampo.Numerico)]
    public int IdentificacaoRegistro { get; init; } = 7;

    /// <summary>Tipo de inscrição do beneficiário, posições 2-3: 01 CPF, 02 CNPJ (nota 22).</summary>
    [CampoCnab("Tipo de Inscrição do Beneficiário", 2, 2, TipoCampo.Numerico)]
    public int TipoInscricaoBeneficiario { get; init; }

    /// <summary>CPF/CNPJ do beneficiário, posições 4-17.</summary>
    [CampoCnab("CPF/CNPJ do Beneficiário", 4, 14, TipoCampo.Numerico)]
    public string InscricaoBeneficiario { get; init; } = string.Empty;

    /// <summary>Prefixo da agência, posições 18-21 (nota 02).</summary>
    [CampoCnab("Prefixo da Agência", 18, 4, TipoCampo.Numerico)]
    public int Agencia { get; init; }

    /// <summary>DV do prefixo da agência, posição 22 (nota 02).</summary>
    [CampoCnab("DV do Prefixo da Agência", 22, 1, TipoCampo.Alfanumerico)]
    public string DvAgencia { get; init; } = string.Empty;

    /// <summary>Conta corrente do beneficiário, posições 23-30 (nota 02).</summary>
    [CampoCnab("Número da Conta Corrente", 23, 8, TipoCampo.Numerico)]
    public long Conta { get; init; }

    /// <summary>DV da conta corrente, posição 31 (nota 02).</summary>
    [CampoCnab("DV da Conta Corrente", 31, 1, TipoCampo.Alfanumerico)]
    public string DvConta { get; init; } = string.Empty;

    /// <summary>Número do convênio de cobrança (7 dígitos), posições 32-38.</summary>
    [CampoCnab("Número do Convênio de Cobrança", 32, 7, TipoCampo.Numerico)]
    public int Convenio { get; init; }

    /// <summary>Código de controle da empresa, posições 39-63 (nota 23).</summary>
    [CampoCnab("Código de Controle da Empresa", 39, 25, TipoCampo.Alfanumerico)]
    public string CodigoControleEmpresa { get; init; } = string.Empty;

    /// <summary>Nosso número, posições 64-80: convênio (64-70) + sequencial (71-80), sem DV (nota 06).</summary>
    [CampoCnab("Nosso Número", 64, 17, TipoCampo.Numerico)]
    public string NossoNumero { get; init; } = string.Empty;

    /// <summary>Número da prestação (81-82) e grupo de valor (83-84): "0000".</summary>
    [CampoCnab("Prestação e Grupo de Valor", 81, 4, TipoCampo.Filler, ConteudoFiller = "0")]
    public string Zeros81A84 { get; init; } = string.Empty;

    /// <summary>Complemento, posições 85-87, brancos.</summary>
    [CampoCnab("Complemento 85-87", 85, 3, TipoCampo.Filler)]
    public string Complemento85A87 { get; init; } = string.Empty;

    /// <summary>Indicativo de mensagem ou sacador/avalista, posição 88: branco ou "A" (nota 13).</summary>
    [CampoCnab("Indicativo de Mensagem ou Sacador/Avalista", 88, 1, TipoCampo.Alfanumerico)]
    public string IndicativoSacador { get; init; } = string.Empty;

    /// <summary>Prefixo do título, posições 89-91, brancos.</summary>
    [CampoCnab("Prefixo do Título", 89, 3, TipoCampo.Filler)]
    public string PrefixoTitulo { get; init; } = string.Empty;

    /// <summary>Variação da carteira, posições 92-94 (nota 02).</summary>
    [CampoCnab("Variação da Carteira", 92, 3, TipoCampo.Numerico)]
    public int VariacaoCarteira { get; init; }

    /// <summary>Conta caução (95, "0") e número do borderô (96-101, "000000").</summary>
    [CampoCnab("Conta Caução e Borderô", 95, 7, TipoCampo.Filler, ConteudoFiller = "0")]
    public string Zeros95A101 { get; init; } = string.Empty;

    /// <summary>Tipo de cobrança, posições 102-106: brancos para a modalidade simples (nota 24).</summary>
    [CampoCnab("Tipo de Cobrança", 102, 5, TipoCampo.Alfanumerico)]
    public string TipoCobranca { get; init; } = string.Empty;

    /// <summary>Carteira de cobrança, posições 107-108 (nota 25).</summary>
    [CampoCnab("Carteira de Cobrança", 107, 2, TipoCampo.Numerico)]
    public int Carteira { get; init; }

    /// <summary>Comando, posições 109-110: "01" registro de títulos (nota 20).</summary>
    [CampoCnab("Comando", 109, 2, TipoCampo.Numerico)]
    public int Comando { get; init; } = 1;

    /// <summary>Seu número, posições 111-120 (nota 05).</summary>
    [CampoCnab("Seu Número", 111, 10, TipoCampo.Alfanumerico)]
    public string SeuNumero { get; init; } = string.Empty;

    /// <summary>Data de vencimento, posições 121-126 (DDMMAA, nota 08).</summary>
    [CampoCnab("Data de Vencimento", 121, 6, TipoCampo.DataDdMmAa)]
    public DateOnly? DataVencimento { get; init; }

    /// <summary>Valor do título, posições 127-139, 9(11)V99 (nota 19).</summary>
    [CampoCnab("Valor do Título", 127, 13, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal Valor { get; init; }

    /// <summary>Número do banco, posições 140-142: "001".</summary>
    [CampoCnab("Número do Banco", 140, 3, TipoCampo.Numerico)]
    public int Banco { get; init; } = 1;

    /// <summary>Prefixo da agência cobradora, posições 143-146: "0000" (nota 26).</summary>
    [CampoCnab("Prefixo da Agência Cobradora", 143, 4, TipoCampo.Filler, ConteudoFiller = "0")]
    public string AgenciaCobradora { get; init; } = string.Empty;

    /// <summary>DV do prefixo da agência cobradora, posição 147: branco.</summary>
    [CampoCnab("DV da Agência Cobradora", 147, 1, TipoCampo.Filler)]
    public string DvAgenciaCobradora { get; init; } = string.Empty;

    /// <summary>Espécie de título, posições 148-149 (nota 07).</summary>
    [CampoCnab("Espécie de Título", 148, 2, TipoCampo.Numerico)]
    public int Especie { get; init; }

    /// <summary>Aceite do título, posição 150: "N" ou "A" (nota 27).</summary>
    [CampoCnab("Aceite do Título", 150, 1, TipoCampo.Alfanumerico)]
    public string Aceite { get; init; } = "N";

    /// <summary>Data de emissão, posições 151-156 (DDMMAA, nota 28).</summary>
    [CampoCnab("Data de Emissão", 151, 6, TipoCampo.DataDdMmAa)]
    public DateOnly DataEmissao { get; init; }

    /// <summary>Primeira instrução codificada, posições 157-158 (nota 09).</summary>
    [CampoCnab("Instrução Codificada 1", 157, 2, TipoCampo.Numerico)]
    public int Instrucao1 { get; init; }

    /// <summary>Segunda instrução codificada, posições 159-160 (nota 09).</summary>
    [CampoCnab("Instrução Codificada 2", 159, 2, TipoCampo.Numerico)]
    public int Instrucao2 { get; init; }

    /// <summary>Juros de mora por dia de atraso, posições 161-173, 9(11)V99 (nota 10).</summary>
    [CampoCnab("Juros de Mora por Dia", 161, 13, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal JurosDia { get; init; }

    /// <summary>Data limite para concessão de desconto, posições 174-179 (DDMMAA, nota 11).</summary>
    [CampoCnab("Data Limite para Desconto", 174, 6, TipoCampo.DataDdMmAa)]
    public DateOnly? DataLimiteDesconto { get; init; }

    /// <summary>Valor do desconto, posições 180-192 (nota 29).</summary>
    [CampoCnab("Valor do Desconto", 180, 13, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal Desconto { get; init; }

    /// <summary>Valor do IOF / quantidade de unidade variável, posições 193-205: zeros fora da carteira 12 (nota 30).</summary>
    [CampoCnab("Valor do IOF", 193, 13, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal Iof { get; init; }

    /// <summary>Valor do abatimento, posições 206-218 (nota 31).</summary>
    [CampoCnab("Valor do Abatimento", 206, 13, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal Abatimento { get; init; }

    /// <summary>Tipo de inscrição do pagador, posições 219-220: 00 isento, 01 CPF, 02 CNPJ (nota 32).</summary>
    [CampoCnab("Tipo de Inscrição do Pagador", 219, 2, TipoCampo.Numerico)]
    public int TipoInscricaoPagador { get; init; }

    /// <summary>CNPJ ou CPF do pagador, posições 221-234 (nota 33).</summary>
    [CampoCnab("CNPJ/CPF do Pagador", 221, 14, TipoCampo.Numerico)]
    public string InscricaoPagador { get; init; } = string.Empty;

    /// <summary>Nome do pagador, posições 235-271.</summary>
    [CampoCnab("Nome do Pagador", 235, 37, TipoCampo.Alfanumerico)]
    public string NomePagador { get; init; } = string.Empty;

    /// <summary>Complemento, posições 272-274, brancos.</summary>
    [CampoCnab("Complemento 272-274", 272, 3, TipoCampo.Filler)]
    public string Complemento272A274 { get; init; } = string.Empty;

    /// <summary>Endereço do pagador, posições 275-314.</summary>
    [CampoCnab("Endereço do Pagador", 275, 40, TipoCampo.Alfanumerico)]
    public string EnderecoPagador { get; init; } = string.Empty;

    /// <summary>Bairro do pagador, posições 315-326.</summary>
    [CampoCnab("Bairro do Pagador", 315, 12, TipoCampo.Alfanumerico)]
    public string BairroPagador { get; init; } = string.Empty;

    /// <summary>CEP do pagador, posições 327-334.</summary>
    [CampoCnab("CEP do Pagador", 327, 8, TipoCampo.Numerico)]
    public int CepPagador { get; init; }

    /// <summary>Cidade do pagador, posições 335-349.</summary>
    [CampoCnab("Cidade do Pagador", 335, 15, TipoCampo.Alfanumerico)]
    public string CidadePagador { get; init; } = string.Empty;

    /// <summary>UF do pagador, posições 350-351.</summary>
    [CampoCnab("UF do Pagador", 350, 2, TipoCampo.Alfanumerico)]
    public string UfPagador { get; init; } = string.Empty;

    /// <summary>Observações/mensagem ou sacador/avalista, posições 352-391 (nota 13).</summary>
    [CampoCnab("Observações ou Sacador/Avalista", 352, 40, TipoCampo.Alfanumerico)]
    public string ObservacoesOuSacador { get; init; } = string.Empty;

    /// <summary>Número de dias para protesto, posições 392-393 (nota 34; só com a instrução 06).</summary>
    [CampoCnab("Número de Dias para Protesto", 392, 2, TipoCampo.Alfanumerico)]
    public string DiasProtesto { get; init; } = string.Empty;

    /// <summary>Indicador de recebimento parcial, posição 394: "N", "S" ou branco (nota 38).</summary>
    [CampoCnab("Indicador de Recebimento Parcial", 394, 1, TipoCampo.Alfanumerico)]
    public string RecebimentoParcial { get; init; } = string.Empty;

    /// <summary>Sequencial de registro, posições 395-400 (nota 35).</summary>
    [CampoCnab("Sequencial de Registro", 395, 6, TipoCampo.Numerico)]
    public int NumeroSequencial { get; init; }
}

/// <summary>Registro detalhe opcional tipo 5, serviço 99 — multa (campos 01.5-08.5, notas 14-17).</summary>
[RegistroCnab(Codigos400.TamanhoRegistro)]
public sealed record MultaRemessaBancoDoBrasil400
{
    /// <summary>Identificação do registro, posição 1: "5".</summary>
    [CampoCnab("Identificação do Registro Transação", 1, 1, TipoCampo.Numerico)]
    public int IdentificacaoRegistro { get; init; } = 5;

    /// <summary>Tipo de serviço, posições 2-3: "99" (cobrança de multa).</summary>
    [CampoCnab("Tipo de Serviço", 2, 2, TipoCampo.Alfanumerico)]
    public string TipoServico { get; init; } = "99";

    /// <summary>Código da multa, posição 4: 1 valor, 2 percentual, 9 dispensar (nota 15).</summary>
    [CampoCnab("Código de Multa", 4, 1, TipoCampo.Numerico)]
    public int CodigoMulta { get; init; }

    /// <summary>Data de início da cobrança da multa, posições 5-10 (DDMMAA, nota 16).</summary>
    [CampoCnab("Data de Início da Multa", 5, 6, TipoCampo.DataDdMmAa)]
    public DateOnly? DataInicio { get; init; }

    /// <summary>Valor ou percentual da multa, posições 11-22, com duas decimais (nota 17).</summary>
    [CampoCnab("Valor/Percentual da Multa", 11, 12, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal Valor { get; init; }

    /// <summary>Quantidade de dias para recebimento após o vencimento, posições 23-25 (nota 37).</summary>
    [CampoCnab("Dias para Recebimento após Vencimento", 23, 3, TipoCampo.Numerico)]
    public int DiasRecebimentoAposVencimento { get; init; }

    /// <summary>Complemento, posições 26-394, brancos.</summary>
    [CampoCnab("Complemento 26-394", 26, 369, TipoCampo.Filler)]
    public string Complemento { get; init; } = string.Empty;

    /// <summary>Número sequencial do registro no arquivo, posições 395-400.</summary>
    [CampoCnab("Sequencial do Registro", 395, 6, TipoCampo.Numerico)]
    public int NumeroSequencial { get; init; }
}

/// <summary>Trailer de remessa CNAB 400 do Banco do Brasil (registro 9, campos 01.9-03.9).</summary>
[RegistroCnab(Codigos400.TamanhoRegistro)]
public sealed record TrailerRemessaBancoDoBrasil400
{
    /// <summary>Identificação do registro trailer, posição 1: "9".</summary>
    [CampoCnab("Identificação do Registro Trailer", 1, 1, TipoCampo.Numerico)]
    public int IdentificacaoRegistro { get; init; } = 9;

    /// <summary>Complemento, posições 2-394, brancos.</summary>
    [CampoCnab("Complemento 2-394", 2, 393, TipoCampo.Filler)]
    public string Complemento { get; init; } = string.Empty;

    /// <summary>Número sequencial do registro no arquivo, posições 395-400.</summary>
    [CampoCnab("Sequencial do Registro", 395, 6, TipoCampo.Numerico)]
    public int NumeroSequencial { get; init; }
}
