namespace Cnab.Layouts.Cnab240.Registros;

using Cnab.Arquivo;

// CAIXA SIGCB 67.118 v031, §3.6.3, pp. 40–41.
// https://www.caixa.gov.br/Downloads/cobranca-caixa/Manual_de_Leiaute_de_Arquivo_Eletronico_CNAB_240.pdf#page=40
[RegistroCnab(Codigos240.TamanhoRegistro)]
internal sealed record SegmentoTCaixa240
{
    [CampoCnab("Código do Banco", 1, 3, TipoCampo.Numerico)]
    public int Banco { get; init; }

    [CampoCnab("Lote de Serviço", 4, 4, TipoCampo.Numerico)]
    public int Lote { get; init; }

    [CampoCnab("Tipo de Registro", 8, 1, TipoCampo.Numerico)]
    public int TipoRegistro { get; init; }

    [CampoCnab("Sequencial do Registro no Lote", 9, 5, TipoCampo.Numerico)]
    public int Sequencial { get; init; }

    [CampoCnab("Código do Segmento", 14, 1, TipoCampo.Alfanumerico)]
    public string Segmento { get; init; } = string.Empty;

    [CampoCnab("Código de Movimento Retorno", 16, 2, TipoCampo.Numerico)]
    public int CodigoMovimento { get; init; }

    [CampoCnab("Código do Beneficiário", 24, 7, TipoCampo.Numerico)]
    public string CodigoBeneficiario { get; init; } = string.Empty;

    [CampoCnab("Número do Banco de Pagadores", 33, 3, TipoCampo.Numerico)]
    public int BancoPagadores { get; init; }

    [CampoCnab("Modalidade SINCO", 39, 1, TipoCampo.Numerico)]
    public int ModalidadeSinco { get; init; }

    [CampoCnab("Identificação do Título no Banco", 40, 17, TipoCampo.Numerico)]
    public string NossoNumero { get; init; } = string.Empty;

    [CampoCnab("DV do Nosso Número", 57, 1, TipoCampo.Numerico)]
    public int DvNossoNumero { get; init; }

    [CampoCnab("Código da Carteira", 58, 1, TipoCampo.Numerico)]
    public int Carteira { get; init; }

    [CampoCnab("Número do Documento de Cobrança", 59, 11, TipoCampo.Alfanumerico)]
    public string NumeroDocumento { get; init; } = string.Empty;

    [CampoCnab("Data de Vencimento", 74, 8, TipoCampo.DataDdMmAaaa)]
    public DateOnly? DataVencimento { get; init; }

    [CampoCnab("Valor Nominal do Título", 82, 15, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal Valor { get; init; }

    [CampoCnab("Código do Banco Recebedor", 97, 3, TipoCampo.Numerico)]
    public int BancoCobrador { get; init; }

    [CampoCnab("Código da Agência Recebedora", 100, 5, TipoCampo.Numerico)]
    public int AgenciaCobradora { get; init; }

    [CampoCnab("DV da Agência Recebedora", 105, 1, TipoCampo.Numerico)]
    public string DvAgenciaCobradora { get; init; } = string.Empty;

    [CampoCnab("Identificação do Título na Empresa", 106, 25, TipoCampo.Alfanumerico)]
    public string IdentificacaoTituloEmpresa { get; init; } = string.Empty;

    [CampoCnab("Código da Moeda", 131, 2, TipoCampo.Numerico)]
    public int CodigoMoeda { get; init; }

    [CampoCnab("Tipo de Inscrição do Pagador", 133, 1, TipoCampo.Numerico)]
    public int TipoInscricaoPagador { get; init; }

    [CampoCnab("Número de Inscrição do Pagador", 134, 15, TipoCampo.Numerico)]
    public string NumeroInscricaoPagador { get; init; } = string.Empty;

    [CampoCnab("Nome do Pagador", 149, 40, TipoCampo.Alfanumerico)]
    public string NomePagador { get; init; } = string.Empty;

    [CampoCnab("Valor da Tarifa/Custas", 199, 15, TipoCampo.NumericoDecimal, decimais: 2)]
    public decimal ValorTarifa { get; init; }

    [CampoCnab("Motivo da Ocorrência", 214, 10, TipoCampo.Alfanumerico)]
    public string MotivoOcorrencia { get; init; } = string.Empty;
}
