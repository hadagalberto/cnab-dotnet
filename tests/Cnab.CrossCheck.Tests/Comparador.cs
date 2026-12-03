namespace Cnab.CrossCheck.Tests;

/// <summary>Um campo comparado entre as duas bibliotecas.</summary>
/// <param name="Registro">
/// Registro onde o campo fica: "0" header de arquivo, "P"/"Q"/"R" segmentos,
/// "5" trailer de lote e "9" trailer de arquivo (CNAB 240); "1" detalhe e
/// "9" trailer (CNAB 400; no BB, "0" header, "7" detalhe e "5" multa).
/// </param>
/// <param name="Posicao">Posição inicial (1-based), como nos manuais.</param>
/// <param name="Tamanho">Quantidade de posições.</param>
/// <param name="Nome">Nome do campo, usado na lista de exceções.</param>
public sealed record Campo(string Registro, int Posicao, int Tamanho, string Nome);

/// <summary>
/// Uma diferença conhecida e documentada entre as duas bibliotecas. Cada
/// entrada diz por que a diferença não é um defeito desta biblioteca (ou por
/// que não foi possível decidir sem o manual).
/// </summary>
public sealed record DiferencaConhecida(int Banco, int Layout, string Campo, string Motivo);

/// <summary>
/// Compara as faixas de posições implementadas pelas duas bibliotecas.
/// </summary>
public static class Comparador
{
    /// <summary>
    /// Campos CNAB 240 comparados. Posições do FEBRABAN V10.9 (header de
    /// arquivo, segmentos P/Q/R, trailers); onde o banco tem layout próprio o
    /// campo cobre o bloco inteiro e a lista de exceções explica.
    /// </summary>
    public static readonly IReadOnlyList<Campo> Campos240 =
    [
        new("0", 18, 15, "empresa: tipo e número de inscrição"),
        new("P", 38, 20, "nosso número"),
        new("P", 58, 1, "código da carteira"),
        new("P", 78, 8, "vencimento"),
        new("P", 86, 15, "valor"),
        new("P", 107, 2, "espécie"),
        new("P", 118, 9, "juros: código e data"),
        new("P", 127, 15, "juros: valor"),
        new("Q", 18, 16, "pagador: tipo e número de inscrição"),
        new("Q", 129, 8, "pagador: CEP"),
        new("R", 66, 24, "multa: código, data e valor"),
        new("5", 18, 6, "trailer de lote: quantidade de registros"),
        new("9", 18, 12, "trailer de arquivo: lotes e registros"),
    ];

    /// <summary>
    /// Campos CNAB 240 do banco: o nosso número usa a faixa do manual do banco
    /// quando ela não é 38-57 inteira — Santander H7815 v6 45-57 (33-42 é a
    /// conta cobrança FIDC, 43-44 brancos), CAIXA 40-57 (modalidade +
    /// identificação; 38-39 não verificados) e Sicredi 38-46 (8 + DV).
    /// </summary>
    public static IReadOnlyList<Campo> Campos240DoBanco(int banco)
    {
        Campo? nossoNumero = banco switch
        {
            33 => new("P", 45, 13, "nosso número"),
            104 => new("P", 40, 18, "nosso número"),
            748 => new("P", 38, 9, "nosso número"),
            _ => null,
        };
        var campos = Campos240.Select(c => nossoNumero is not null && c.Nome == nossoNumero.Nome ? nossoNumero : c);
        return banco == 1 ? [.. campos, ConvenioBb] : [.. campos];
    }

    /// <summary>Bloco do convênio BB no header de arquivo (Particularidades BB, campo 07.0).</summary>
    public static readonly Campo ConvenioBb = new("0", 33, 20, "BB: convênio, carteira e variação");

    /// <summary>Campos CNAB 400 comparados, por banco (posições do manual de cada banco).</summary>
    public static IReadOnlyList<Campo> Campos400(int banco) => banco switch
    {
        // Banco do Brasil, "Layout de Arquivo Remessa CNAB400" (CBR641,
        // março/2018): header 0, detalhe 7, multa 5 (serviço 99) e trailer 9.
        1 =>
        [
            new("0", 27, 14, "BB: agência, conta e DVs do header"),
            new("0", 130, 7, "BB: convênio líder"),
            new("7", 2, 16, "empresa: tipo e número de inscrição"),
            new("7", 18, 21, "BB: agência, conta, DVs e convênio"),
            new("7", 64, 17, "nosso número"),
            new("7", 92, 3, "BB: variação da carteira"),
            new("7", 107, 4, "carteira e comando"),
            new("7", 121, 6, "vencimento"),
            new("7", 127, 13, "valor"),
            new("7", 148, 2, "espécie"),
            new("7", 161, 13, "juros: valor por dia"),
            new("7", 219, 16, "pagador: tipo e número de inscrição"),
            new("7", 327, 8, "pagador: CEP"),
            new("5", 1, 22, "BB: registro de multa"),
            new("9", 395, 6, "trailer: sequencial"),
        ],

        // Itaú, "Cobrança Bancária CNAB 400" — registro detalhe tipo 1.
        341 =>
        [
            new("1", 2, 16, "empresa: tipo e número de inscrição"),
            new("1", 63, 8, "nosso número"),
            new("1", 84, 3, "carteira"),
            new("1", 121, 6, "vencimento"),
            new("1", 127, 13, "valor"),
            new("1", 148, 2, "espécie"),
            new("1", 161, 13, "juros: valor por dia"),
            new("1", 219, 16, "pagador: tipo e número de inscrição"),
            new("1", 327, 8, "pagador: CEP"),
            new("9", 395, 6, "trailer: sequencial"),
        ],

        // Bradesco CNAB 400 — registro detalhe tipo 1 (posições de
        // RegistrosBradesco400; o manual não pôde ser aberto nesta revisão).
        237 =>
        [
            new("1", 21, 17, "identificação da empresa: carteira, agência e conta"),
            new("1", 71, 12, "nosso número e DV"),
            new("1", 121, 6, "vencimento"),
            new("1", 127, 13, "valor"),
            new("1", 148, 2, "espécie"),
            new("1", 161, 13, "juros: valor por dia"),
            new("1", 219, 16, "pagador: tipo e número de inscrição"),
            new("1", 327, 8, "pagador: CEP"),
            new("9", 395, 6, "trailer: sequencial"),
        ],

        // Sicredi CNAB 400 — registro detalhe tipo 1 (posições de
        // RegistrosSicredi400).
        748 =>
        [
            new("1", 48, 9, "nosso número e DV"),
            new("1", 121, 6, "vencimento"),
            new("1", 127, 13, "valor"),
            new("1", 149, 1, "espécie"),
            new("1", 161, 13, "juros: valor por dia"),
            new("1", 219, 16, "pagador: tipo e número de inscrição"),
            new("1", 327, 8, "pagador: CEP"),
        ],
        _ => throw new ArgumentOutOfRangeException(nameof(banco), banco, "Banco sem caso CNAB 400."),
    };

    /// <summary>
    /// Diferenças conhecidas. Cada uma foi conferida no manual quando ele
    /// estava disponível; as demais estão marcadas como não verificadas.
    /// </summary>
    public static readonly IReadOnlyList<DiferencaConhecida> Excecoes =
    [
        new(33, 240, "código da carteira",
            "H7815 v6 nota 5 aceita '1' (cobrança simples eletrônica com registro) e '5' (rápida com registro); "
                + "a BoletoNetCore escolhe 5 para a carteira 101, esta biblioteca usa 1 (C006)."),
        new(33, 240, "espécie",
            "H7815 v6 nota 20 não tem DMI; esta biblioteca grava 02 (DM). A BoletoNetCore grava 03, "
                + "código que não existe na tabela do Santander."),
        new(341, 240, "espécie",
            "Itaú jan/2017 nota 11: 01 = duplicata mercantil, 03 = nota de seguro. A BoletoNetCore grava 03 (C015 DMI)."),
        new(341, 400, "espécie",
            "Itaú, nota de espécie: 01 = duplicata mercantil. A BoletoNetCore grava 99 (diversos) para DMI."),
        new(1, 400, "espécie",
            "BB CBR641 (março/2018) nota 07: 01 = duplicata mercantil; a tabela não tem o código 99. "
                + "A BoletoNetCore grava 99 para DMI."),
        new(237, 400, "espécie",
            "Não verificado no manual Bradesco (não acessível). Esta biblioteca grava 01 (duplicata); "
                + "a BoletoNetCore grava 99 (outros) para DMI."),
        new(756, 240, "nosso número",
            "Não verificado no manual Sicoob (não acessível). Mesmo número e DV nas duas (comparado à parte "
                + "em Sicoob_NossoNumeroEDvIguais), mas a BoletoNetCore grava NN com 10 posições + parcela + "
                + "modalidade + tipo de formulário em 38-57, e esta biblioteca grava NN com 8 posições."),
        new(237, 240, "multa: código, data e valor",
            "A BoletoNetCore não emite o segmento R para o Bradesco; esta biblioteca emite R quando há multa."),
        new(237, 240, "trailer de lote: quantidade de registros", "Consequência do segmento R (ver multa)."),
        new(237, 240, "trailer de arquivo: lotes e registros", "Consequência do segmento R (ver multa)."),
        new(341, 240, "multa: código, data e valor",
            "A BoletoNetCore não emite o segmento R para o Itaú; o manual Itaú (jan/2017) prevê o segmento R "
                + "com a multa em 66-89."),
        new(341, 240, "trailer de lote: quantidade de registros", "Consequência do segmento R (ver multa)."),
        new(341, 240, "trailer de arquivo: lotes e registros", "Consequência do segmento R (ver multa)."),
        new(33, 240, "multa: código, data e valor",
            "A BoletoNetCore não emite o segmento R para o Santander; o H7815 v6 prevê o segmento R."),
        new(33, 240, "trailer de lote: quantidade de registros", "Consequência do segmento R (ver multa)."),
        new(33, 240, "trailer de arquivo: lotes e registros", "Consequência do segmento R (ver multa)."),
    ];

    /// <summary>Lista as divergências fora da lista de exceções.</summary>
    public static IReadOnlyList<string> Divergencias(Caso caso, IReadOnlyList<string> nosso, IReadOnlyList<string> deles)
    {
        var layout = caso.Cnab240 ? 240 : 400;
        var campos = caso.Cnab240 ? Campos240DoBanco(caso.Banco) : Campos400(caso.Banco);
        var divergencias = new List<string>();
        foreach (var campo in campos)
        {
            if (Excecoes.Any(e => e.Banco == caso.Banco && e.Layout == layout && e.Campo == campo.Nome))
            {
                continue;
            }

            var a = Registro(nosso, campo.Registro, caso.Cnab240);
            var b = Registro(deles, campo.Registro, caso.Cnab240);
            if (a is null || b is null)
            {
                divergencias.Add($"{campo.Nome}: registro {campo.Registro} ausente em "
                    + (a is null ? "Cnab" : "BoletoNetCore"));
                continue;
            }

            var valorA = a.Substring(campo.Posicao - 1, campo.Tamanho);
            var valorB = b.Substring(campo.Posicao - 1, campo.Tamanho);
            if (!string.Equals(valorA, valorB, StringComparison.Ordinal))
            {
                divergencias.Add(
                    $"{campo.Nome} ({campo.Registro} {campo.Posicao}-{campo.Posicao + campo.Tamanho - 1}): "
                        + $"Cnab \"{valorA}\" x BoletoNetCore \"{valorB}\"");
            }
        }

        return divergencias;
    }

    /// <summary>Primeiro registro do tipo pedido.</summary>
    public static string? Registro(IReadOnlyList<string> linhas, string registro, bool cnab240)
    {
        if (!cnab240)
        {
            return linhas.FirstOrDefault(l => l.Length == 400 && l[..1] == registro);
        }

        return registro switch
        {
            "P" or "Q" or "R" => linhas.FirstOrDefault(l => l.Length == 240 && l[7] == '3' && l[13..14] == registro),
            _ => linhas.FirstOrDefault(l => l.Length == 240 && l[7..8] == registro),
        };
    }
}
