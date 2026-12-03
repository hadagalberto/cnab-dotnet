namespace Cnab.Cli;

using Cnab.Modelo;

/// <summary>JSON de entrada aceito por <c>cnab generate</c>.</summary>
public sealed class EntradaGeracao
{
    /// <summary>Data de geração do arquivo (AAAA-MM-DD). Obrigatória.</summary>
    public DateOnly? DataGeracao { get; set; }

    /// <summary>Hora de geração do arquivo (HH:mm:ss ou HHmmss). Padrão: 00:00:00.</summary>
    public string? HoraGeracao { get; set; }

    /// <summary>Número sequencial do arquivo (NSA). Padrão: 1.</summary>
    public int? NumeroSequencialArquivo { get; set; }

    /// <summary>Número da remessa. Padrão: 1.</summary>
    public int NumeroRemessa { get; set; } = 1;

    /// <summary>Convênio junto ao banco (quando aplicável).</summary>
    public string Convenio { get; set; } = string.Empty;

    /// <summary>Banco do Brasil: carteira do convênio (CNAB 240, header e segmento P).</summary>
    public string CarteiraBb { get; set; } = string.Empty;

    /// <summary>Banco do Brasil: variação da carteira, 3 dígitos (CNAB 240 e 400).</summary>
    public string VariacaoCarteiraBb { get; set; } = string.Empty;

    /// <summary>Código do beneficiário (CAIXA, Bradesco, Sicredi).</summary>
    public string CodigoBeneficiario { get; set; } = string.Empty;

    /// <summary>Código do produto (Bradesco).</summary>
    public string CodigoProduto { get; set; } = string.Empty;

    /// <summary>Cedente/beneficiário e sua conta.</summary>
    public EntradaCedente? Cedente { get; set; }

    /// <summary>Títulos da remessa (um lote de cobrança no CNAB 240).</summary>
    public IReadOnlyList<EntradaTitulo>? Titulos { get; set; }
}

/// <summary>Cedente e conta no JSON de entrada.</summary>
public sealed class EntradaCedente
{
    /// <summary>Nome/razão social.</summary>
    public string? Nome { get; set; }

    /// <summary>CPF ou CNPJ (com ou sem pontuação).</summary>
    public string? Documento { get; set; }

    /// <summary>Agência, apenas dígitos e sem DV.</summary>
    public string? Agencia { get; set; }

    /// <summary>DV da agência, quando o banco usar.</summary>
    public string? DvAgencia { get; set; }

    /// <summary>Conta corrente, apenas dígitos e sem DV.</summary>
    public string? Conta { get; set; }

    /// <summary>DV da conta, quando o banco usar.</summary>
    public string? DvConta { get; set; }

    /// <summary>DV agência/conta, quando o banco usar campo único.</summary>
    public string? DvAgenciaConta { get; set; }

    /// <summary>
    /// Sicredi e Sicoob: cooperativa, posto e código do beneficiário/cliente,
    /// usados no DV do nosso número.
    /// </summary>
    public DadosCooperativa? DadosCooperativa { get; set; }
}

/// <summary>Título no JSON de entrada.</summary>
public sealed class EntradaTitulo
{
    /// <summary>Identificação do título no banco.</summary>
    public string? NossoNumero { get; set; }

    /// <summary>Número do documento ("seu número").</summary>
    public string? NumeroDocumento { get; set; }

    /// <summary>Espécie do documento (nome do enum ou valor numérico).</summary>
    public EspecieDocumento Especie { get; set; } = EspecieDocumento.DuplicataMercantilIndicacao;

    /// <summary>Data de emissão.</summary>
    public DateOnly? DataEmissao { get; set; }

    /// <summary>Data de vencimento.</summary>
    public DateOnly? DataVencimento { get; set; }

    /// <summary>Valor nominal.</summary>
    public decimal Valor { get; set; }

    /// <summary>Carteira de cobrança.</summary>
    public string Carteira { get; set; } = string.Empty;

    /// <summary>Pagador/sacado.</summary>
    public EntradaPagador? Pagador { get; set; }

    /// <summary>Juros de mora (tipo, valor e data de início).</summary>
    public Juros? Juros { get; set; }

    /// <summary>Multa por atraso (tipo, valor e data de início).</summary>
    public Multa? Multa { get; set; }

    /// <summary>Desconto até a data limite.</summary>
    public Desconto? Desconto { get; set; }

    /// <summary>Valor do abatimento.</summary>
    public decimal? Abatimento { get; set; }

    /// <summary>Instrução de protesto/negativação.</summary>
    public Protesto? Protesto { get; set; }

    /// <summary>Sacador/avalista (emitente original do título).</summary>
    public EntradaSacador? SacadorAvalista { get; set; }

    /// <summary>Mensagens/instruções livres para o boleto.</summary>
    public IReadOnlyList<string>? Instrucoes { get; set; }
}

/// <summary>Sacador/avalista no JSON de entrada.</summary>
public sealed class EntradaSacador
{
    /// <summary>Nome/razão social.</summary>
    public string? Nome { get; set; }

    /// <summary>CPF ou CNPJ.</summary>
    public string? Documento { get; set; }
}

/// <summary>Pagador no JSON de entrada.</summary>
public sealed class EntradaPagador
{
    /// <summary>Nome/razão social.</summary>
    public string? Nome { get; set; }

    /// <summary>CPF ou CNPJ.</summary>
    public string? Documento { get; set; }

    /// <summary>Endereço (opcional, mas necessário para os segmentos Q/CNAB 240).</summary>
    public EntradaEndereco? Endereco { get; set; }
}

/// <summary>Endereço no JSON de entrada.</summary>
public sealed class EntradaEndereco
{
    /// <summary>Logradouro.</summary>
    public string Logradouro { get; set; } = string.Empty;

    /// <summary>Bairro.</summary>
    public string Bairro { get; set; } = string.Empty;

    /// <summary>Cidade.</summary>
    public string Cidade { get; set; } = string.Empty;

    /// <summary>UF (duas letras maiúsculas).</summary>
    public string Uf { get; set; } = string.Empty;

    /// <summary>CEP com 8 dígitos.</summary>
    public string Cep { get; set; } = string.Empty;
}
