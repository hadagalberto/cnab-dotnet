namespace Cnab.Layouts.Cnab400.Registros;

using Cnab.Arquivo;

// Banco do Brasil, CBR643 Pos7 (novembro/2026), pp. 3–16.
// https://www.bb.com.br/docs/pub/emp/empl/dwn/Doc2628CBR643Pos7.pdf

[RegistroCnab(Codigos400.TamanhoRegistro)]
internal sealed record HeaderRetornoBancoDoBrasil400
{
    [CampoCnab("Tipo de Registro", 1, 1, TipoCampo.Numerico)]
    public int IdentificacaoRegistro { get; init; }

    [CampoCnab("Código Remessa/Retorno", 2, 1, TipoCampo.Numerico)]
    public int CodigoRetorno { get; init; }

    [CampoCnab("Agência", 27, 4, TipoCampo.Numerico)]
    public int Agencia { get; init; }

    [CampoCnab("DV da Agência", 31, 1, TipoCampo.Alfanumerico)]
    public string DvAgencia { get; init; } = string.Empty;

    [CampoCnab("Conta Corrente", 32, 8, TipoCampo.Numerico)]
    public int Conta { get; init; }

    [CampoCnab("DV da Conta", 40, 1, TipoCampo.Alfanumerico)]
    public string DvConta { get; init; } = string.Empty;

    [CampoCnab("Nome do Cedente", 47, 30, TipoCampo.Alfanumerico)]
    public string NomeCedente { get; init; } = string.Empty;

    [CampoCnab("Banco", 77, 3, TipoCampo.Numerico)]
    public int Banco { get; init; }

    [CampoCnab("Nome do Banco", 80, 15, TipoCampo.Alfanumerico)]
    public string NomeBanco { get; init; } = string.Empty;

    [CampoCnab("Data da Gravação", 95, 6, TipoCampo.DataDdMmAa)]
    public DateOnly? DataGeracao { get; init; }

    [CampoCnab("Sequencial do Retorno", 101, 7, TipoCampo.Numerico)]
    public int NumeroRetorno { get; init; }

    [CampoCnab("Número de Convênio", 150, 7, TipoCampo.Numerico)]
    public string Convenio { get; init; } = string.Empty;

    [CampoCnab("Sequencial do Registro", 395, 6, TipoCampo.Numerico)]
    public int Sequencial { get; init; }
}

[RegistroCnab(Codigos400.TamanhoRegistro)]
internal sealed record DetalheRetornoBancoDoBrasil400
{
    [CampoCnab("Tipo de Registro", 1, 1, TipoCampo.Numerico)]
    public int TipoRegistro { get; init; }

    [CampoCnab("Agência", 18, 4, TipoCampo.Numerico)]
    public int Agencia { get; init; }

    [CampoCnab("DV da Agência", 22, 1, TipoCampo.Alfanumerico)]
    public string DvAgencia { get; init; } = string.Empty;

    [CampoCnab("Conta Corrente", 23, 8, TipoCampo.Numerico)]
    public int Conta { get; init; }

    [CampoCnab("DV da Conta", 31, 1, TipoCampo.Alfanumerico)]
    public string DvConta { get; init; } = string.Empty;

    [CampoCnab("Número de Convênio", 32, 7, TipoCampo.Numerico)]
    public string Convenio { get; init; } = string.Empty;

    [CampoCnab("Controle do Participante", 39, 25, TipoCampo.Alfanumerico)]
    public string ControleParticipante { get; init; } = string.Empty;

    [CampoCnab("Nosso Número", 64, 17, TipoCampo.Numerico)]
    public string NossoNumero { get; init; } = string.Empty;

    [CampoCnab("Tipo de Cobrança", 81, 1, TipoCampo.Numerico)]
    public int TipoCobranca { get; init; }

    [CampoCnab("Natureza do Recebimento", 87, 2, TipoCampo.Numerico)]
    public int Natureza { get; init; }

    [CampoCnab("Variação da Carteira", 92, 3, TipoCampo.Numerico)]
    public int VariacaoCarteira { get; init; }

    [CampoCnab("Carteira", 107, 2, TipoCampo.Numerico)]
    public int Carteira { get; init; }

    [CampoCnab("Comando", 109, 2, TipoCampo.Numerico)]
    public int Comando { get; init; }

    [CampoCnab("Data da Liquidação", 111, 6, TipoCampo.DataDdMmAa)]
    public DateOnly? DataOcorrencia { get; init; }

    [CampoCnab("Número do Boleto do Cedente", 117, 10, TipoCampo.Alfanumerico)]
    public string SeuNumero { get; init; } = string.Empty;

    [CampoCnab("Data de Vencimento", 147, 6, TipoCampo.DataDdMmAa)]
    public DateOnly? DataVencimento { get; init; }

    [CampoCnab("Valor do Boleto", 153, 13, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal ValorTitulo { get; init; }

    [CampoCnab("Data do Crédito", 176, 6, TipoCampo.DataDdMmAa)]
    public DateOnly? DataCredito { get; init; }

    [CampoCnab("Valor da Tarifa", 182, 7, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal Tarifa { get; init; }

    [CampoCnab("Outras Despesas", 189, 13, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal OutrasDespesas { get; init; }

    [CampoCnab("IOF do Desconto", 215, 13, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal Iof { get; init; }

    [CampoCnab("Abatimento", 228, 13, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal Abatimento { get; init; }

    [CampoCnab("Desconto Concedido", 241, 13, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal Desconto { get; init; }

    [CampoCnab("Valor Recebido", 254, 13, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal ValorPago { get; init; }

    [CampoCnab("Juros de Mora", 267, 13, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal JurosMora { get; init; }

    [CampoCnab("Valor do Lançamento", 306, 13, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal ValorLancamento { get; init; }

    [CampoCnab("Indicativo de Débito/Crédito", 319, 1, TipoCampo.Numerico)]
    public int DebitoCredito { get; init; }

    [CampoCnab("Sequencial do Registro", 395, 6, TipoCampo.Numerico)]
    public int Sequencial { get; init; }
}

[RegistroCnab(Codigos400.TamanhoRegistro)]
internal sealed record TrailerRetornoBancoDoBrasil400
{
    [CampoCnab("Tipo de Registro", 1, 1, TipoCampo.Numerico)]
    public int TipoRegistro { get; init; }

    [CampoCnab("Código Remessa/Retorno", 2, 1, TipoCampo.Numerico)]
    public int CodigoRetorno { get; init; }

    [CampoCnab("Banco", 5, 3, TipoCampo.Numerico)]
    public int Banco { get; init; }

    [CampoCnab("Quantidade Cobrança Simples", 18, 8, TipoCampo.Numerico)]
    public int QuantidadeSimples { get; init; }

    [CampoCnab("Valor Total Cobrança Simples", 26, 14, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal ValorSimples { get; init; }

    [CampoCnab("Número do Aviso Cobrança Simples", 40, 8, TipoCampo.Numerico)]
    public int AvisoSimples { get; init; }

    [CampoCnab("Quantidade Cobrança Vinculada", 58, 8, TipoCampo.Numerico)]
    public int QuantidadeVinculada { get; init; }

    [CampoCnab("Valor Total Cobrança Vinculada", 66, 14, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal ValorVinculada { get; init; }

    [CampoCnab("Número do Aviso Cobrança Vinculada", 80, 8, TipoCampo.Numerico)]
    public int AvisoVinculada { get; init; }

    [CampoCnab("Quantidade Cobrança Caucionada", 98, 8, TipoCampo.Numerico)]
    public int QuantidadeCaucionada { get; init; }

    [CampoCnab("Valor Total Cobrança Caucionada", 106, 14, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal ValorCaucionada { get; init; }

    [CampoCnab("Número do Aviso Cobrança Caucionada", 120, 8, TipoCampo.Numerico)]
    public int AvisoCaucionada { get; init; }

    [CampoCnab("Quantidade Cobrança Descontada", 138, 8, TipoCampo.Numerico)]
    public int QuantidadeDescontada { get; init; }

    [CampoCnab("Valor Total Cobrança Descontada", 146, 14, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal ValorDescontada { get; init; }

    [CampoCnab("Número do Aviso Cobrança Descontada", 160, 8, TipoCampo.Numerico)]
    public int AvisoDescontada { get; init; }

    [CampoCnab("Quantidade Cobrança Vendor", 218, 8, TipoCampo.Numerico)]
    public int QuantidadeVendor { get; init; }

    [CampoCnab("Valor Total Cobrança Vendor", 226, 14, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal ValorVendor { get; init; }

    [CampoCnab("Número do Aviso Cobrança Vendor", 240, 8, TipoCampo.Numerico)]
    public int AvisoVendor { get; init; }

    [CampoCnab("Sequencial do Registro", 395, 6, TipoCampo.Numerico)]
    public int Sequencial { get; init; }
}

[RegistroCnab(Codigos400.TamanhoRegistro)]
internal sealed record AuxiliarRetornoBancoDoBrasil400
{
    [CampoCnab("Tipo de Registro", 1, 1, TipoCampo.Numerico)]
    public int TipoRegistro { get; init; }

    [CampoCnab("Conteúdo do Registro Auxiliar", 2, 399, TipoCampo.Alfanumerico)]
    public string Conteudo { get; init; } = string.Empty;
}
