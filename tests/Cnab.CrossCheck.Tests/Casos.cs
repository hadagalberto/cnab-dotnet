namespace Cnab.CrossCheck.Tests;

using System.Text;
using Cnab.Layouts.Cnab240;
using Cnab.Layouts.Cnab400;
using Cnab.Modelo;
using Bnc = BoletoNetCore;

/// <summary>
/// Um título sintético descrito uma vez e montado nas duas bibliotecas. Cada
/// caso traz os parâmetros que cada biblioteca espera para o mesmo banco
/// (por exemplo, a BoletoNetCore recebe o nosso número sem DV e calcula o
/// DV; esta biblioteca recebe a base e calcula o DV pelo próprio algoritmo).
/// Todos os dados são fictícios: CNPJ/CPF de exemplo com DV válido.
/// </summary>
public sealed record Caso
{
    public required int Banco { get; init; }

    public required bool Cnab240 { get; init; }

    public string Agencia { get; init; } = "0057";

    public string DvAgencia { get; init; } = "0";

    public string Conta { get; init; } = "12345";

    public string DvConta { get; init; } = "7";

    // --- BoletoNetCore ---
    public required string CarteiraBnc { get; init; }

    public string VariacaoBnc { get; init; } = string.Empty;

    public string CodigoBnc { get; init; } = "1234567";

    public string CodigoDvBnc { get; init; } = string.Empty;

    public string OperacaoContaBnc { get; init; } = string.Empty;

    public string NossoNumeroBnc { get; init; } = "2";

    // --- Cnab ---
    public required string NossoNumeroCnab { get; init; }

    public required string CarteiraCnab { get; init; }

    public string Convenio { get; init; } = string.Empty;

    public string CodigoBeneficiario { get; init; } = string.Empty;

    public string CarteiraBb { get; init; } = string.Empty;

    public string VariacaoCarteiraBb { get; init; } = string.Empty;

    public DadosCooperativa? DadosCooperativa { get; init; }

    // --- Juros (padrão: R$ 0,50 por dia nas duas bibliotecas) ---
    public bool SemJuros { get; init; }

    public TipoJuros TipoJurosCnab { get; init; } = TipoJuros.ValorDiario;

    public decimal ValorJurosCnab { get; init; } = 0.50m;

    /// <summary>
    /// Valor por dia dado à BoletoNetCore. Nos casos com percentual, é a conta
    /// feita à mão no teste (a BoletoNetCore só grava valor por dia para BB,
    /// Santander, CAIXA, Bradesco e Itaú no CNAB 240).
    /// </summary>
    public decimal ValorJurosDiaBnc { get; init; } = 0.50m;

    // --- Protesto (padrão: nenhum nesta biblioteca; NaoProtestar na BoletoNetCore) ---
    public Protesto? ProtestoCnab { get; init; }

    public Bnc.TipoCodigoProtesto ProtestoBnc { get; init; } = Bnc.TipoCodigoProtesto.NaoProtestar;

    public int DiasProtestoBnc { get; init; }

    public override string ToString() => $"{Banco:000}/{(Cnab240 ? 240 : 400)}";
}

/// <summary>Monta e gera os arquivos dos casos nas duas bibliotecas.</summary>
public static class Geracao
{
    public const string CnpjEmpresa = "11222333000181";

    public const string CpfPagador = DocumentoFiscal.CpfExemplo;

    private static readonly DateOnly Emissao = new(2026, 11, 20);

    private static readonly DateOnly Vencimento = new(2026, 12, 20);

    private static readonly DateOnly InicioEncargos = new(2026, 12, 21);

    public static IReadOnlyList<string> GerarCnab(Caso caso)
    {
        var banco = Bancos.Obter(caso.Banco);
        var cedente = new Cedente
        {
            Nome = "EMPRESA TESTE LTDA",
            Documento = new DocumentoFiscal(CnpjEmpresa),
            Conta = new ContaBancaria
            {
                Banco = banco,
                Agencia = caso.Agencia,
                DvAgencia = caso.DvAgencia,
                Conta = caso.Conta,
                DvConta = caso.DvConta,
            },
            DadosCooperativa = caso.DadosCooperativa,
        };
        var titulo = new Titulo
        {
            NossoNumero = caso.NossoNumeroCnab,
            NumeroDocumento = "NF000001",
            Especie = EspecieDocumento.DuplicataMercantilIndicacao,
            DataEmissao = Emissao,
            DataVencimento = Vencimento,
            Valor = 1500.50m,
            Carteira = caso.CarteiraCnab,
            Juros = caso.SemJuros
                ? null
                : new Juros { Tipo = caso.TipoJurosCnab, Valor = caso.ValorJurosCnab, DataInicio = InicioEncargos },
            Multa = new Multa { Tipo = TipoMulta.Percentual, Valor = 2.00m, DataInicio = InicioEncargos },
            Protesto = caso.ProtestoCnab,
            Pagador = new Pagador
            {
                Nome = "PAGADOR TESTE LTDA",
                Documento = new DocumentoFiscal(CpfPagador),
                Endereco = new Endereco
                {
                    Logradouro = "RUA DAS FLORES",
                    Bairro = "CENTRO",
                    Cidade = "BRASILIA",
                    Uf = "DF",
                    Cep = "70000000",
                },
            },
        };

        if (caso.Cnab240)
        {
            return GeradorRemessa240.GerarLinhas(new Remessa240
            {
                Banco = banco,
                Cedente = cedente,
                NumeroSequencialArquivo = 1,
                DataGeracao = Emissao,
                HoraGeracao = new TimeOnly(10, 15, 30),
                Convenio = caso.Convenio,
                CodigoBeneficiario = caso.CodigoBeneficiario,
                CodigoProduto = "009",
                CarteiraBb = caso.CarteiraBb,
                VariacaoCarteiraBb = caso.VariacaoCarteiraBb,
                LotesCobranca = [new LoteCobranca { Cedente = cedente, Numero = 1, Titulos = [titulo] }],
            });
        }

        return GeradorRemessa400.GerarLinhas(new Remessa400
        {
            Banco = banco,
            Cedente = cedente,
            NumeroSequencialArquivo = 1,
            DataGeracao = Emissao,
            CodigoBeneficiario = caso.CodigoBeneficiario,
            CodigoProduto = "009",
            Posto = caso.DadosCooperativa?.Posto ?? string.Empty,
            Cooperativa = caso.DadosCooperativa?.Cooperativa ?? string.Empty,
            ConvenioBb = caso.Convenio,
            VariacaoCarteiraBb = caso.VariacaoCarteiraBb,
            Titulos = [titulo],
        });
    }

    public static IReadOnlyList<string> GerarBoletoNetCore(Caso caso)
    {
        var banco = Bnc.Banco.Instancia(caso.Banco);
        banco.Beneficiario = new Bnc.Beneficiario
        {
            CPFCNPJ = CnpjEmpresa,
            Nome = "EMPRESA TESTE LTDA",
            Codigo = caso.CodigoBnc,
            CodigoDV = caso.CodigoDvBnc,
            ContaBancaria = new Bnc.ContaBancaria
            {
                Agencia = caso.Agencia,
                DigitoAgencia = caso.DvAgencia,
                Conta = caso.Conta,
                DigitoConta = caso.DvConta,
                OperacaoConta = caso.OperacaoContaBnc,
                CarteiraPadrao = caso.CarteiraBnc,
                VariacaoCarteiraPadrao = caso.VariacaoBnc,
                TipoCarteiraPadrao = Bnc.TipoCarteira.CarteiraCobrancaSimples,
                TipoFormaCadastramento = Bnc.TipoFormaCadastramento.ComRegistro,
                TipoImpressaoBoleto = Bnc.TipoImpressaoBoleto.Empresa,
            },
            Endereco = new Bnc.Endereco
            {
                LogradouroEndereco = "RUA A",
                LogradouroNumero = "1",
                Bairro = "CENTRO",
                Cidade = "BRASILIA",
                UF = "DF",
                CEP = "70000000",
            },
        };
        banco.FormataBeneficiario();

        var boleto = new Bnc.Boleto(banco)
        {
            Pagador = new Bnc.Pagador
            {
                Nome = "PAGADOR TESTE LTDA",
                CPFCNPJ = CpfPagador,
                Endereco = new Bnc.Endereco
                {
                    LogradouroEndereco = "RUA DAS FLORES",
                    LogradouroNumero = string.Empty,
                    Bairro = "CENTRO",
                    Cidade = "BRASILIA",
                    UF = "DF",
                    CEP = "70000000",
                },
            },
            DataEmissao = Emissao.ToDateTime(TimeOnly.MinValue),
            DataProcessamento = Emissao.ToDateTime(TimeOnly.MinValue),
            DataVencimento = Vencimento.ToDateTime(TimeOnly.MinValue),
            ValorTitulo = 1500.50m,
            NossoNumero = caso.NossoNumeroBnc,
            NumeroDocumento = "NF000001",
            EspecieDocumento = Bnc.TipoEspecieDocumento.DMI,
            Aceite = "N",
            ValorJurosDia = caso.SemJuros ? 0m : caso.ValorJurosDiaBnc,
            // Sem juros, data mínima: a BoletoNetCore grava zeros em 119-126,
            // como esta biblioteca (Sicredi 28.3P aceita "preenchida com zeros").
            // Santander: a BoletoNetCore grava DataJuros como recebe, então o
            // chamador informa o que a nota 22 do H7815 pede para o código 1:
            // o vencimento. Esta biblioteca recebe o primeiro dia cobrado
            // (21/12) e converte; o oráculo da data é o manual, em
            // JurosMultaDescontoTests.Santander_*.
            DataJuros = caso.SemJuros ? DateTime.MinValue
                : (caso.Banco == 33 ? Vencimento : InicioEncargos).ToDateTime(TimeOnly.MinValue),
            TipoJuros = Bnc.TipoJuros.Simples,
            PercentualMulta = 2.00m,
            DataMulta = InicioEncargos.ToDateTime(TimeOnly.MinValue),
            TipoCodigoMulta = Bnc.Enums.TipoCodigoMulta.Percentual,
            CodigoProtesto = caso.ProtestoBnc,
            DiasProtesto = caso.DiasProtestoBnc,
        };
        boleto.ValidarDados();

        var boletos = new Bnc.Boletos { Banco = banco };
        boletos.Add(boleto);
        using var memoria = new MemoryStream();
        var tipo = caso.Cnab240 ? Bnc.TipoArquivo.CNAB240 : Bnc.TipoArquivo.CNAB400;
        new Bnc.ArquivoRemessa(banco, tipo, 1, null).GerarArquivoRemessa(boletos, memoria, false);
        // A BoletoNetCore termina as linhas com Environment.NewLine (LF no
        // Linux, CRLF no Windows); só o conteúdo das linhas é comparado.
        return Encoding.Latin1.GetString(memoria.ToArray())
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(l => l.TrimEnd('\r'))
            .ToArray();
    }
}
