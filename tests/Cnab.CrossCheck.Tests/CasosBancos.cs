namespace Cnab.CrossCheck.Tests;

using Cnab.Modelo;

/// <summary>Os casos por banco/layout suportados pelas duas bibliotecas.</summary>
public static class CasosBancos
{
    public static readonly Caso BancoDoBrasil240 = new()
    {
        Banco = 1,
        Cnab240 = true,
        CarteiraBnc = "17",
        VariacaoBnc = "019",
        CodigoBnc = "1234567",
        NossoNumeroCnab = "0000000002",
        CarteiraCnab = "17",
        Convenio = "1234567",
        CarteiraBb = "17",
        VariacaoCarteiraBb = "019",
    };

    public static readonly Caso Santander240 = new()
    {
        Banco = 33,
        Cnab240 = true,
        CarteiraBnc = "101",
        NossoNumeroCnab = "000000000002",
        CarteiraCnab = "101",
        Convenio = "1234567",
    };

    public static readonly Caso Caixa240 = new()
    {
        Banco = 104,
        Cnab240 = true,
        CarteiraBnc = "SIG14",
        NossoNumeroCnab = "000000000000002",
        CarteiraCnab = "14",
        CodigoBeneficiario = "1234567",
    };

    public static readonly Caso Bradesco240 = new()
    {
        Banco = 237,
        Cnab240 = true,
        CarteiraBnc = "09",
        NossoNumeroCnab = "00000000002",
        CarteiraCnab = "09",
    };

    public static readonly Caso Itau240 = new()
    {
        Banco = 341,
        Cnab240 = true,
        CarteiraBnc = "109",
        NossoNumeroCnab = "00000002",
        CarteiraCnab = "109",
    };

    public static readonly Caso Sicredi240 = new()
    {
        Banco = 748,
        Cnab240 = true,
        Agencia = "0165",
        CarteiraBnc = "1",
        VariacaoBnc = "A",
        CodigoBnc = "00623",
        OperacaoContaBnc = "02",
        NossoNumeroCnab = "26200002",
        CarteiraCnab = "1",
        DadosCooperativa = new DadosCooperativa { Cooperativa = "0165", Posto = "02", CodigoBeneficiario = "00623" },
    };

    public static readonly Caso Sicoob240 = new()
    {
        Banco = 756,
        Cnab240 = true,
        Agencia = "0001",
        CarteiraBnc = "1",
        VariacaoBnc = "01",
        CodigoBnc = "000001",
        CodigoDvBnc = "9",
        NossoNumeroBnc = "21",
        NossoNumeroCnab = "0000021",
        CarteiraCnab = "1",
        DadosCooperativa = new DadosCooperativa { Cooperativa = "0001", CodigoCliente = "0000000019" },
    };

    // Plano de melhorias 2026-12, item 11: BB CNAB 400, convênio de 7
    // dígitos, carteira 17 variação 019, numeração pela empresa.
    public static readonly Caso BancoDoBrasil400 = BancoDoBrasil240 with
    {
        Cnab240 = false,
        NossoNumeroCnab = "2",
        CarteiraBb = string.Empty,
    };

    public static readonly Caso Bradesco400 = Bradesco240 with { Cnab240 = false, CodigoBeneficiario = "1234567" };

    public static readonly Caso Itau400 = Itau240 with { Cnab240 = false };

    public static readonly Caso Sicredi400 = Sicredi240 with { Cnab240 = false, CodigoBeneficiario = "00623" };

    public static Caso Obter(string nome) =>
        (Caso)(typeof(CasosBancos).GetField(nome)?.GetValue(null)
            ?? throw new ArgumentException($"Caso desconhecido: {nome}", nameof(nome)));
}
