namespace Cnab.Layouts.Cnab400;

using System.Collections.ObjectModel;
using Cnab.Modelo;

/// <summary>
/// Constantes do padrão CNAB 400 (cobrança). Os identificadores de registro e
/// a largura de 400 posições são comuns aos manuais citados em
/// <c>docs/layouts.md</c>: Itaú (janeiro/2017), Bradesco (4008.524.0121 v17),
/// Sicredi (manual CNAB 400 v2.1), Inter (manual CNAB 400 V2.2, 26/08/2024) e
/// Banco do Brasil (CBR641, março/2018).
/// </summary>
public static class Codigos400
{
    /// <summary>Comprimento de todo registro CNAB 400, em posições.</summary>
    public const int TamanhoRegistro = 400;

    /// <summary>Header de arquivo (todos os bancos).</summary>
    public const int HeaderArquivo = 0;

    /// <summary>Registro de título / transação (todos os bancos).</summary>
    public const int Detalhe = 1;

    /// <summary>Registro de mensagem (Itaú/Bradesco/Sicredi).</summary>
    public const int Mensagem = 2;

    /// <summary>Registro de multa (Itaú).</summary>
    public const int Multa = 2;

    /// <summary>Registro de rateio (Itaú = 4, Bradesco = 3).</summary>
    public const int RateioItau = 4;

    /// <summary>Registro de rateio do Bradesco.</summary>
    public const int RateioBradesco = 3;

    /// <summary>Registro complementar de e-mail/sacador (Itaú = 5).</summary>
    public const int ComplementoItau = 5;

    /// <summary>Trailer de arquivo (todos os bancos).</summary>
    public const int TrailerArquivo = 9;

    /// <summary>Código "remessa" (empresa → banco).</summary>
    public const int Remessa = 1;

    /// <summary>Código "retorno" (banco → empresa).</summary>
    public const int Retorno = 2;

    /// <summary>Moeda real no código de barras (posição 4).</summary>
    public const int MoedaReal = 9;

    /// <summary>Literal do serviço de cobrança nos headers (Bradesco/Itaú/Sicredi).</summary>
    public const string LiteralCobranca = "COBRANCA";

    /// <summary>Literal de remessa nos headers.</summary>
    public const string LiteralRemessa = "REMESSA";

    /// <summary>Literal de retorno nos headers.</summary>
    public const string LiteralRetorno = "RETORNO";

    /// <summary>Código do serviço de cobrança nos headers ("01").</summary>
    public const string CodigoServicoCobranca = "01";

    /// <summary>
    /// Códigos de espécie documental (FEBRABAN C007, domínio de dois dígitos
    /// adotado também nos manuais CNAB 400 de Itaú e Bradesco), por tipo do
    /// domínio. O mesmo mapa é usado pelo gerador CNAB 240 neste repositório.
    /// </summary>
    public static IReadOnlyDictionary<EspecieDocumento, int> Especies { get; } =
        new ReadOnlyDictionary<EspecieDocumento, int>(new Dictionary<EspecieDocumento, int>
        {
            [EspecieDocumento.DuplicataMercantilIndicacao] = 1,
            [EspecieDocumento.DuplicataRural] = 2,
            [EspecieDocumento.NotaPromissoria] = 3,
            [EspecieDocumento.NotaPromissoriaRural] = 4,
            [EspecieDocumento.NotaSeguros] = 5,
            [EspecieDocumento.Recibo] = 6,
            [EspecieDocumento.LetraCambio] = 7,
            [EspecieDocumento.NotaDebito] = 8,
            [EspecieDocumento.DuplicataServicoIndicacao] = 9,
            [EspecieDocumento.Outros] = 13,
        });

    /// <summary>
    /// Espécies do Itaú CNAB 400 (manual "Cobrança Bancária — CNAB 400",
    /// janeiro/2017, nota 10 "Espécie"): 01 duplicata mercantil, 02 nota
    /// promissória, 03 nota de seguro, 05 recibo, 08 duplicata de serviço,
    /// 09 letra de câmbio, 13 nota de débitos, 99 diversos.
    /// </summary>
    public static IReadOnlyDictionary<EspecieDocumento, int> EspeciesItau { get; } =
        new ReadOnlyDictionary<EspecieDocumento, int>(new Dictionary<EspecieDocumento, int>
        {
            [EspecieDocumento.DuplicataMercantilIndicacao] = 1,
            [EspecieDocumento.NotaPromissoria] = 2,
            [EspecieDocumento.NotaSeguros] = 3,
            [EspecieDocumento.Recibo] = 5,
            [EspecieDocumento.DuplicataServicoIndicacao] = 8,
            [EspecieDocumento.LetraCambio] = 9,
            [EspecieDocumento.NotaDebito] = 13,
            [EspecieDocumento.Outros] = 99,
        });

    /// <summary>
    /// Espécies do Banco do Brasil CNAB 400 (manual CBR641, março/2018, nota
    /// 07): 01 duplicata mercantil, 02 nota promissória, 03 nota de seguro,
    /// 05 recibo, 08 letra de câmbio, 12 duplicata de serviço, 13 nota de
    /// débito. A tabela não tem código para "outros".
    /// </summary>
    public static IReadOnlyDictionary<EspecieDocumento, int> EspeciesBancoDoBrasil { get; } =
        new ReadOnlyDictionary<EspecieDocumento, int>(new Dictionary<EspecieDocumento, int>
        {
            [EspecieDocumento.DuplicataMercantilIndicacao] = 1,
            [EspecieDocumento.NotaPromissoria] = 2,
            [EspecieDocumento.NotaSeguros] = 3,
            [EspecieDocumento.Recibo] = 5,
            [EspecieDocumento.LetraCambio] = 8,
            [EspecieDocumento.DuplicataServicoIndicacao] = 12,
            [EspecieDocumento.NotaDebito] = 13,
        });

    /// <summary>Código da espécie na tabela do banco; falha quando o banco não publica código.</summary>
    /// <param name="tabela">Tabela de espécies do banco.</param>
    /// <param name="especie">Espécie do título.</param>
    /// <param name="fonte">Banco e nota do manual, para a mensagem de erro.</param>
    /// <returns>Código numérico.</returns>
    /// <exception cref="ArgumentException">Espécie sem código na tabela.</exception>
    internal static int CodigoEspecie(IReadOnlyDictionary<EspecieDocumento, int> tabela, EspecieDocumento especie, string fonte) =>
        tabela.TryGetValue(especie, out var codigo)
            ? codigo
            : throw new ArgumentException($"Espécie {especie} não tem código na tabela de {fonte}.", nameof(especie));
}
