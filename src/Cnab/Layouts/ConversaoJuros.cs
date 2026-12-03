namespace Cnab.Layouts;

using System.Globalization;
using Cnab.Modelo;

/// <summary>
/// Conversão dos juros do domínio (<see cref="TipoJuros"/>) para o valor em
/// reais por dia de atraso, usada por todo campo de remessa que é "valor de
/// mora por dia" ou que só pode receber o percentual numa base diferente da
/// pedida.
/// </summary>
/// <remarks>
/// Convenção: percentuais incidem sobre o valor do título; o percentual
/// mensal é dividido por 30 (mês comercial). Nenhum manual lido fixa esse
/// divisor: a C018/C020 do CNAB 240 V10.9 só dizem "taxa mensal", e o
/// Santander (H7815, nota 21) diz apenas que a taxa mensal "será calculado por
/// dia de atraso". 30 é a convenção já adotada na conversão do CNAB 400
/// (item 2 do plano 2026-12). Arredondamento comercial (afastado de zero) em
/// 2 casas.
/// <para>
/// Limite: abaixo de R$ 0,005 por dia o valor arredonda para zero e é
/// rejeitado. Com taxa mensal p%, isso ocorre para títulos abaixo de
/// 15 / p reais (1% a.m.: menos de R$ 15,00); com taxa diária p%, abaixo de
/// 0,5 / p reais. Perto do limite o arredondamento pesa: R$ 50,00 a 1% a.m.
/// dá R$ 0,0167 → R$ 0,02 por dia, ou 1,2% a.m. Só os campos que não têm
/// código de taxa mensal passam por aqui com taxa mensal.
/// </para>
/// </remarks>
internal static class ConversaoJuros
{
    /// <summary>
    /// Valor em reais por dia de atraso equivalente aos juros do título, ou
    /// zero quando o título não tem juros.
    /// </summary>
    /// <param name="titulo">Título com juros opcionais.</param>
    /// <returns>Valor por dia, com 2 casas decimais.</returns>
    /// <exception cref="ArgumentException">
    /// Os juros pedidos arredondam para R$ 0,00 por dia: gravá-los assim
    /// faria o título sair sem juros, sem aviso.
    /// </exception>
    internal static decimal ValorDiarioEmReais(Titulo titulo)
    {
        if (titulo.Juros is not { } juros)
        {
            return 0m;
        }

        var diario = juros.Tipo switch
        {
            TipoJuros.ValorDiario => juros.Valor,
            TipoJuros.PercentualDiario => titulo.Valor * juros.Valor / 100m,
            TipoJuros.PercentualMensal => titulo.Valor * juros.Valor / 100m / 30m,
            _ => throw new ArgumentOutOfRangeException(
                nameof(titulo), juros.Tipo, "Tipo de juros sem conversão para valor diário."),
        };

        var arredondado = decimal.Round(diario, 2, MidpointRounding.AwayFromZero);
        if (arredondado == 0m)
        {
            throw new ArgumentException(
                string.Create(
                    CultureInfo.InvariantCulture,
                    $"Juros {juros.Tipo} de {juros.Valor} sobre o título {titulo.NumeroDocumento} ")
                    + "resultam em R$ 0,00 por dia de atraso; informe um valor maior ou retire os juros.",
                nameof(titulo));
        }

        return arredondado;
    }
}
