namespace Cnab.Tests;

using System.Globalization;
using Cnab.Layouts.Cnab240;
using Cnab.Modelo;
using FsCheck;
using FsCheck.Fluent;
using Xunit;

/// <summary>
/// Plano de melhorias 2026-12, item 10: <see cref="CalculadoraDeTotais"/>
/// precisa concordar com o arquivo gerado. Oráculo: a contagem das linhas
/// entre o header de lote (tipo 1) e o trailer de lote (tipo 5), inclusive,
/// no próprio arquivo, que é a definição de G057 ("quantidade de registros do
/// lote", FEBRABAN V10.9) — independente do valor que o gerador grava em 18-23.
/// </summary>
public class CalculadoraDeTotaisTests
{
    private static readonly int[] Bancos240 = [1, 33, 104, 237, 341, 748, 756];

    [Fact]
    public void QuantidadeRegistros_IgualAoTrailerGerado()
    {
        var gen =
            from codigo in Gen.Elements(Bancos240)
            from flags in Gen.Choose(0, 7).ArrayOf().Where(a => a.Length is > 0 and <= 12)
            select (codigo, flags);

        Prop.ForAll(gen.ToArbitrary(), caso =>
        {
            var remessa = Milestone3Fixtures.Remessa240(Bancos.Obter(caso.codigo));
            var modelo = remessa.LotesCobranca[0].Titulos[0];
            var titulos = caso.flags.Select(f => modelo with
            {
                Multa = (f & 1) != 0
                    ? new Multa { Tipo = TipoMulta.Percentual, Valor = 2m, DataInicio = new DateOnly(2026, 12, 21) }
                    : null,
                Desconto = (f & 2) != 0
                    ? new Desconto { Valor = 10m, DataLimite = new DateOnly(2026, 12, 15) }
                    : null,
                Instrucoes = (f & 4) != 0 ? ["NAO RECEBER APOS 30 DIAS"] : [],
            }).ToList();
            var lote = remessa.LotesCobranca[0] with { Titulos = titulos };
            remessa = remessa with { LotesCobranca = [lote] };

            var linhas = GeradorRemessa240.GerarLinhas(remessa);
            var inicio = linhas.ToList().FindIndex(l => l[7] == '1');
            var fim = linhas.ToList().FindIndex(l => l[7] == '5');
            var contadas = fim - inicio + 1;
            var noTrailer = int.Parse(linhas[fim].Substring(17, 6), CultureInfo.InvariantCulture);
            var calculado = CalculadoraDeTotais.QuantidadeRegistros(lote);

            return (calculado == contadas && noTrailer == contadas)
                .Label($"banco {caso.codigo}: helper {calculado}, trailer {noTrailer}, linhas {contadas}");
        }).QuickCheckThrowOnFailure();
    }
}
