namespace Cnab.Tests;

using System.Globalization;
using Cnab.Layouts.Cnab240;
using Cnab.Layouts.Cnab400;
using Cnab.Modelo;
using Xunit;

/// <summary>
/// Códigos e valores de juros, multa e desconto nas remessas CNAB 240
/// (segmentos P e R) e CNAB 400. Todos os valores esperados vêm dos manuais
/// ou de conta escrita no comentário, nunca da saída desta biblioteca.
/// </summary>
/// <remarks>
/// Fontes (ver docs/layouts.md):
/// <list type="bullet">
/// <item>FEBRABAN 240 V10.9 (14/10/2021), p. 55: 27.3P "Código do Juros de
/// Mora" 118, nota C018; 28.3P data 119-126, C019; 29.3P "Juros de Mora por
/// Dia/Taxa" 127-141 (13,2), C020; 30.3P "Código do Desconto 1" 142, C021.
/// p. 57: 14.3R "Código da Multa" 66, G073; 15.3R data 67-74; 16.3R valor
/// 75-89. p. 150: C018 = '1' Valor por Dia, '2' Taxa Mensal, '3' Isento
/// (não há código de taxa diária). p. 181: G073 = '1' Valor Fixo,
/// '2' Percentual.</item>
/// <item>BB, "Particularidades BB — Leiaute CNAB 240" (novembro/2026), 27.3P
/// a 29.3P e 14.3R: códigos de juros 1/2/3; "Caso não tenha multa, informar
/// '0' (zero)".</item>
/// <item>Santander H7815 V6 (fevereiro/2023), p. 8: 127-141 "Valor da
/// mora/dia ou Taxa mensal", "2 Decimais" (a tabela marca "5 Decimais" só no
/// IOF; a nota 18 fala em 5 decimais para "taxa de juros"). Nota 21: 1 valor
/// por dia, 2 taxa mensal, 3 isento.</item>
/// <item>Itaú, "Cobrança FEBRABAN 240" (janeiro/2017), p. 9: 118 = zeros
/// (complemento), 127-141 "valor de mora por dia de atraso" 9(13)V9(2),
/// 142 = zeros (complemento); nota 31 (p. 32): código da multa 0/1/2.</item>
/// </list>
/// Título dos fixtures: R$ 1.500,50, vencimento 20/12/2026, juros a partir
/// de 21/12/2026. Contas usadas abaixo (arredondamento comercial, 2 casas):
/// <list type="bullet">
/// <item>0,1% ao dia: 1500,50 × 0,1 / 100 = 1,5005 → R$ 1,50/dia.</item>
/// <item>2% ao mês: 1500,50 × 2 / 100 / 30 = 1,000333… → R$ 1,00/dia
/// (mês comercial de 30 dias, a mesma convenção já usada no CNAB 400).</item>
/// <item>0,0001% ao dia: 1500,50 × 0,0001 / 100 = 0,0015005 → R$ 0,00.</item>
/// </list>
/// </remarks>
public class JurosMultaDescontoTests
{
    private static readonly DateOnly InicioJuros = new(2026, 12, 21);

    // ------------------------------------------------------------------
    // CNAB 240, segmento P: taxa diária. A C018 não tem código de taxa
    // diária; antes a biblioteca gravava o código 2 (taxa mensal) com o
    // percentual diário, ou seja, 0,1% ao dia virava 0,1% ao mês (30 vezes
    // menos juros). Agora o percentual diário é convertido no valor por dia
    // (código 1), que a C018/C020 definem sem ambiguidade.
    // ------------------------------------------------------------------
    //
    // Santander: a data esperada era 21122026, o que codificava um defeito.
    // H7815 nota 22: "Informar nesse campo a data do vencimento nos casos de
    // código de mora 1,2 ou 4" — vencimento 20/12/2026.
    [Theory]
    [InlineData(1, "21122026")]
    [InlineData(33, "20122026")]
    [InlineData(104, "21122026")]
    [InlineData(208, "21122026")]
    [InlineData(237, "21122026")]
    [InlineData(748, "21122026")]
    [InlineData(756, "21122026")]
    public void Segmento240P_PercentualDiario_GravadoComoValorPorDia(int banco, string dataJuros)
    {
        var p = SegmentoP(banco, NovoJuros(TipoJuros.PercentualDiario, "0.1"));

        Assert.Equal("1", Pos(p, 118, 118));
        Assert.Equal(dataJuros, Pos(p, 119, 126));
        Assert.Equal("000000000000150", Pos(p, 127, 141));
    }

    // Taxa mensal: código 2 com o percentual (C018 '2', C020 "porcentagem
    // sobre o valor do título"). 2,00% em 13,2 = 000000000000200.
    // Santander incluído: a tabela do H7815 V6 (p. 8) diz "2 Decimais" em
    // 127-141 e marca "5 Decimais" só no IOF (166-180); a nota 18 fala em 5
    // decimais para "taxa de juros", mas a linha da tabela é específica.
    [Theory]
    [InlineData(1)]
    [InlineData(33)]
    [InlineData(104)]
    [InlineData(208)]
    [InlineData(237)]
    [InlineData(748)]
    [InlineData(756)]
    public void Segmento240P_PercentualMensal_CodigoTaxaMensal(int banco)
    {
        var p = SegmentoP(banco, NovoJuros(TipoJuros.PercentualMensal, "2"));

        Assert.Equal("2", Pos(p, 118, 118));
        Assert.Equal("000000000000200", Pos(p, 127, 141));
    }

    // Valor por dia: código 1 com o valor (C018 '1'); R$ 0,50.
    [Theory]
    [InlineData(1)]
    [InlineData(33)]
    [InlineData(104)]
    [InlineData(208)]
    [InlineData(237)]
    [InlineData(748)]
    [InlineData(756)]
    public void Segmento240P_ValorDiario_CodigoValorPorDia(int banco)
    {
        var p = SegmentoP(banco, NovoJuros(TipoJuros.ValorDiario, "0.50"));

        Assert.Equal("1", Pos(p, 118, 118));
        Assert.Equal("000000000000050", Pos(p, 127, 141));
    }

    // Sem juros: C018 '3' = Isento (FEBRABAN; BB 27.3P; Santander nota 21;
    // Sicredi 27.3P "3 - Isento"). Antes saía '0', fora do domínio.
    [Theory]
    [InlineData(1)]
    [InlineData(33)]
    [InlineData(104)]
    [InlineData(208)]
    [InlineData(237)]
    [InlineData(748)]
    public void Segmento240P_SemJuros_CodigoIsento(int banco)
    {
        var p = SegmentoP(banco, juros: null);

        Assert.Equal("3", Pos(p, 118, 118));
        Assert.Equal("00000000", Pos(p, 119, 126));
        Assert.Equal(new string('0', 15), Pos(p, 127, 141));
    }

    // Itaú 240: não há código de juros (118 é complemento '0') e 127-141 é
    // "valor de mora por dia de atraso". Antes o percentual ia cru para um
    // campo em reais: 2% a.m. virava R$ 2,00/dia.
    [Theory]
    [InlineData(TipoJuros.PercentualMensal, "2", "000000000000100")]
    [InlineData(TipoJuros.PercentualDiario, "0.1", "000000000000150")]
    [InlineData(TipoJuros.ValorDiario, "0.50", "000000000000050")]
    public void Itau240P_JurosSempreEmReaisPorDia(TipoJuros tipo, string valor, string esperado)
    {
        var p = SegmentoP(341, NovoJuros(tipo, valor));

        Assert.Equal("0", Pos(p, 118, 118));
        Assert.Equal("21122026", Pos(p, 119, 126));
        Assert.Equal(esperado, Pos(p, 127, 141));
    }

    // Itaú 240, p. 9: 142 é complemento '0' (não há código de desconto);
    // 143-150 data e 151-165 valor do 1º desconto. R$ 10,00 até 15/12/2026.
    [Fact]
    public void Itau240P_Desconto_Posicao142Zero()
    {
        var remessa = Remessa240(341, NovoJuros(TipoJuros.ValorDiario, "0.50"));
        var titulo = remessa.LotesCobranca[0].Titulos[0] with
        {
            Desconto = new Desconto { Valor = 10m, DataLimite = new DateOnly(2026, 12, 15) },
        };
        var p = Linha(ComTitulo(remessa, titulo), 'P');

        Assert.Equal("0", Pos(p, 142, 142));
        Assert.Equal("15122026", Pos(p, 143, 150));
        Assert.Equal("000000000001000", Pos(p, 151, 165));
    }

    // FEBRABAN 30.3P/C021: '1' = valor fixo até a data informada. Sem
    // desconto, '0' (BB 30.3P "No caso em que não há desconto, informar '0'";
    // Santander nota 23 "0 = Isento").
    [Theory]
    [InlineData(1)]
    [InlineData(33)]
    public void Segmento240P_Desconto_CodigoValorFixo(int banco)
    {
        var remessa = Remessa240(banco, NovoJuros(TipoJuros.ValorDiario, "0.50"));
        var semDesconto = Linha(remessa, 'P');
        var titulo = remessa.LotesCobranca[0].Titulos[0] with
        {
            Desconto = new Desconto { Valor = 10m, DataLimite = new DateOnly(2026, 12, 15) },
        };
        var comDesconto = Linha(ComTitulo(remessa, titulo), 'P');

        Assert.Equal("0", Pos(semDesconto, 142, 142));
        Assert.Equal("1", Pos(comDesconto, 142, 142));
        Assert.Equal("15122026", Pos(comDesconto, 143, 150));
        Assert.Equal("000000000001000", Pos(comDesconto, 151, 165));
    }

    // Juros pedidos que arredondam para R$ 0,00 por dia não podem virar
    // "sem juros" em silêncio: 0,0001% a.d. de R$ 1.500,50 = R$ 0,0015.
    [Theory]
    [InlineData(1)]
    [InlineData(341)]
    public void Segmento240P_JurosQueArredondaParaZero_Rejeitado(int banco)
    {
        var remessa = Remessa240(banco, NovoJuros(TipoJuros.PercentualDiario, "0.0001"));

        var erro = Assert.Throws<ArgumentException>(() => GeradorRemessa240.GerarLinhas(remessa));
        Assert.Contains("0,00", erro.Message, StringComparison.Ordinal);
    }

    // Títulos pequenos onde a taxa mensal precisa virar reais por dia (Itaú
    // 240). 1% a.m.: R$ 50,00 × 1 / 100 / 30 = 0,01667 → R$ 0,02 (1,2% a.m.
    // efetivo, custo do centavo); R$ 14,99 × 1 / 100 / 30 = 0,004997 → R$ 0,00,
    // rejeitado. No BB, que tem o código 2, os mesmos títulos saem com a taxa.
    [Fact]
    public void TaxaMensal_TituloPequeno_ArredondaOuRejeitaSoOndeConverte()
    {
        var cinquenta = ComValor(Remessa240(341, NovoJuros(TipoJuros.PercentualMensal, "1")), 50.00m);
        Assert.Equal("000000000000002", Pos(Linha(cinquenta, 'P'), 127, 141));

        var pequeno = ComValor(Remessa240(341, NovoJuros(TipoJuros.PercentualMensal, "1")), 14.99m);
        var erro = Assert.Throws<ArgumentException>(() => GeradorRemessa240.GerarLinhas(pequeno));
        Assert.Contains("0,00", erro.Message, StringComparison.Ordinal);

        var bb = Linha(ComValor(Remessa240(1, NovoJuros(TipoJuros.PercentualMensal, "1")), 14.99m), 'P');
        Assert.Equal("2", Pos(bb, 118, 118));
        Assert.Equal("000000000000100", Pos(bb, 127, 141));
    }

    // ------------------------------------------------------------------
    // CNAB 240, segmento R: G073 = '1' valor fixo, '2' percentual.
    // ------------------------------------------------------------------
    [Theory]
    [InlineData(1)]
    [InlineData(33)]
    [InlineData(341)]
    public void Segmento240R_Multa_CodigoDataValor(int banco)
    {
        // Fixture: multa de 2,00% a partir de 21/12/2026.
        var r = Linha(Remessa240(banco, NovoJuros(TipoJuros.ValorDiario, "0.50")), 'R');

        Assert.Equal("2", Pos(r, 66, 66));
        Assert.Equal("21122026", Pos(r, 67, 74));
        Assert.Equal("000000000000200", Pos(r, 75, 89));
    }

    // Segmento R emitido só por causa de mensagens (sem multa): o código da
    // multa ia em branco. BB 14.3R: "Caso não tenha multa, informar '0'";
    // Itaú nota 31: "0 – não registra a multa", qualquer outro valor fora de
    // 0/1/2 dá "registro inválido"; Santander declara 066 numérico.
    [Theory]
    [InlineData(1)]
    [InlineData(33)]
    [InlineData(341)]
    public void Segmento240R_SemMulta_CodigoZero(int banco)
    {
        var remessa = Remessa240(banco, NovoJuros(TipoJuros.ValorDiario, "0.50"));
        var titulo = remessa.LotesCobranca[0].Titulos[0] with
        {
            Multa = null,
            Instrucoes = ["NAO RECEBER APOS 30 DIAS"],
        };
        var r = Linha(ComTitulo(remessa, titulo), 'R');

        Assert.Equal("0", Pos(r, 66, 66));
        Assert.Equal("00000000", Pos(r, 67, 74));
        Assert.Equal(new string('0', 15), Pos(r, 75, 89));
    }

    // ------------------------------------------------------------------
    // CNAB 400
    // ------------------------------------------------------------------

    // Sicredi 400: a posição 19 diz se 161-173 é valor ("A") ou percentual
    // ("B"), e o percentual era gravado cru para as duas bases, diária e
    // mensal, então uma delas saía 30 vezes errada. O manual CNAB 400 do
    // Sicredi não pôde ser aberto (HTTP 403 em 2026-12-03); BoletoNetCore
    // grava ali o PercentualJurosDia e br_boleto grava percentual/30, ou
    // seja, as duas tratam "B" como taxa diária. Para não depender disso,
    // todo juro vai como valor em reais por dia (tipo "A"), que é unívoco.
    [Theory]
    [InlineData(TipoJuros.PercentualMensal, "2", "0000000000100")]
    [InlineData(TipoJuros.PercentualDiario, "0.1", "0000000000150")]
    [InlineData(TipoJuros.ValorDiario, "0.50", "0000000000050")]
    public void Sicredi400_JurosSempreTipoValorEmReaisPorDia(TipoJuros tipo, string valor, string esperado)
    {
        var detalhe = GeradorRemessa400.GerarLinhas(Remessa400(748, NovoJuros(tipo, valor)))[1];

        Assert.Equal("A", Pos(detalhe, 19, 19));
        Assert.Equal(esperado, Pos(detalhe, 161, 173));
    }

    // Bradesco 400: 66 = identificativo de multa ("2" considera o percentual
    // de 67-70) e não há campo de multa em valor. Uma multa em reais saía
    // com "2" e 0,00%, ou seja, sem multa. BoletoNetCore também só grava
    // percentual nesse layout. Agora é rejeitada com mensagem clara.
    [Fact]
    public void Bradesco400_MultaEmValor_Rejeitada()
    {
        var remessa = Remessa400(237, NovoJuros(TipoJuros.ValorDiario, "0.50"));
        var titulo = remessa.Titulos[0] with
        {
            Multa = new Multa { Tipo = TipoMulta.Valor, Valor = 30m, DataInicio = InicioJuros },
        };

        var erro = Assert.Throws<ArgumentException>(
            () => GeradorRemessa400.GerarLinhas(remessa with { Titulos = [titulo] }));
        Assert.Contains("percentual", erro.Message, StringComparison.OrdinalIgnoreCase);
    }

    // Bradesco 400, multa percentual: 66 = "2", 67-70 = 2,00% → "0200".
    [Fact]
    public void Bradesco400_MultaPercentual_Gravada()
    {
        var detalhe = GeradorRemessa400.GerarLinhas(Remessa400(237, NovoJuros(TipoJuros.ValorDiario, "0.50")))[1];

        Assert.Equal("2", Pos(detalhe, 66, 66));
        Assert.Equal("0200", Pos(detalhe, 67, 70));
    }

    // Mesmo caso do 240: juros pedidos que arredondam para R$ 0,00/dia.
    [Theory]
    [InlineData(341)]
    [InlineData(237)]
    [InlineData(748)]
    [InlineData(77)]
    public void Remessa400_JurosQueArredondaParaZero_Rejeitado(int banco)
    {
        var remessa = Remessa400(banco, NovoJuros(TipoJuros.PercentualDiario, "0.0001"));

        var erro = Assert.Throws<ArgumentException>(() => GeradorRemessa400.GerarLinhas(remessa));
        Assert.Contains("0,00", erro.Message, StringComparison.Ordinal);
    }

    // ------------------------------------------------------------------
    // Santander H7815 V6, notas 21 e 22. Nota 22: "Informar nesse campo a
    // data do vencimento nos casos de código de mora 1,2 ou 4." Para os
    // códigos 5 (tolerância valor por dia) e 6 (tolerância taxa mensal) "poderá
    // ser informada uma data de juros diferente e maior do que a data de
    // vencimento", e "Após esta data passará a ser cobrado" o juro.
    //
    // Leitura usada: com 1/2 a data é o vencimento e o juro corre a partir do
    // dia seguinte; a data da nota 22 é, então, o último dia sem juros. Como
    // Juros.DataInicio é o primeiro dia cobrado, grava-se DataInicio − 1 dia.
    // Se isso cai no vencimento ou antes, vale 1/2 com o vencimento; se cai
    // depois, 5/6. O rótulo da nota 21 ("cobrar juros a partir de") admite a
    // leitura de um dia a menos; a nota 22, que é a regra do campo, diz
    // "após".
    // Vencimento do fixture: 20/12/2026.
    // ------------------------------------------------------------------
    [Theory]
    [InlineData(21)]
    [InlineData(20)]
    [InlineData(10)]
    public void Santander_JurosAteODiaSeguinte_Codigo1ComVencimento(int dia)
    {
        var juros = NovoJuros(TipoJuros.ValorDiario, "0.50") with { DataInicio = new DateOnly(2026, 12, dia) };
        var p = SegmentoP(33, juros);

        Assert.Equal("1", Pos(p, 118, 118));
        Assert.Equal("20122026", Pos(p, 119, 126));
        Assert.Equal("000000000000050", Pos(p, 127, 141));
    }

    // Juro a partir de 25/12: último dia sem juros 24/12, depois do
    // vencimento, então tolerância. Valores: R$ 0,50; 0,1% ao dia sobre
    // R$ 1.500,50 = R$ 1,50 (código 5, valor por dia); 2% a.m. (código 6).
    [Theory]
    [InlineData(TipoJuros.ValorDiario, "0.50", "5", "000000000000050")]
    [InlineData(TipoJuros.PercentualDiario, "0.1", "5", "000000000000150")]
    [InlineData(TipoJuros.PercentualMensal, "2", "6", "000000000000200")]
    public void Santander_JurosDepoisDoDiaSeguinte_CodigoTolerancia(TipoJuros tipo, string valor, string codigo, string esperado)
    {
        var juros = NovoJuros(tipo, valor) with { DataInicio = new DateOnly(2026, 12, 25) };
        var p = SegmentoP(33, juros);

        Assert.Equal(codigo, Pos(p, 118, 118));
        Assert.Equal("24122026", Pos(p, 119, 126));
        Assert.Equal(esperado, Pos(p, 127, 141));
    }

    // Taxa mensal com juro a partir do dia seguinte: código 2 e vencimento.
    [Fact]
    public void Santander_TaxaMensalAPartirDoDiaSeguinte_Codigo2ComVencimento()
    {
        var p = SegmentoP(33, NovoJuros(TipoJuros.PercentualMensal, "2"));

        Assert.Equal("2", Pos(p, 118, 118));
        Assert.Equal("20122026", Pos(p, 119, 126));
    }

    // O golden do Santander tem juros R$ 0,50 a partir de 21/12/2026. Os
    // bytes 119-126 do P foram editados à mão de 21122026 para 20122026
    // (nota 22: vencimento para o código 1).
    [Fact]
    public void GoldenSantander_DataJurosIgualAoVencimento()
    {
        var linhas = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Golden", "033_cobranca_240.rem")).Split("\r\n");
        var p = linhas.Single(l => l.Length == 240 && l[7] == '3' && l[13] == 'P');
        Assert.Equal("120122026", p.Substring(117, 9));
        Assert.Equal("20122026", p.Substring(77, 8));
    }

    private static Juros NovoJuros(TipoJuros tipo, string valor) => new()
    {
        Tipo = tipo,
        Valor = decimal.Parse(valor, CultureInfo.InvariantCulture),
        DataInicio = InicioJuros,
    };

    private static Remessa240 Remessa240(int banco, Juros? juros)
    {
        var remessa = Milestone3Fixtures.Remessa240(Bancos.Obter(banco));
        return ComTitulo(remessa, remessa.LotesCobranca[0].Titulos[0] with { Juros = juros });
    }

    private static Remessa240 ComTitulo(Remessa240 remessa, Titulo titulo) => remessa with
    {
        LotesCobranca = [remessa.LotesCobranca[0] with { Titulos = [titulo] }],
    };

    private static Remessa240 ComValor(Remessa240 remessa, decimal valor) =>
        ComTitulo(remessa, remessa.LotesCobranca[0].Titulos[0] with { Valor = valor });

    private static Remessa400 Remessa400(int banco, Juros? juros)
    {
        var remessa = Milestone3Fixtures.Remessa400(Bancos.Obter(banco));
        return remessa with { Titulos = [remessa.Titulos[0] with { Juros = juros }] };
    }

    private static string SegmentoP(int banco, Juros? juros) => Linha(Remessa240(banco, juros), 'P');

    private static string Linha(Remessa240 remessa, char segmento) =>
        GeradorRemessa240.GerarLinhas(remessa).Single(l => l[7] == '3' && l[13] == segmento);

    private static string Pos(string linha, int inicio, int fim) => linha.Substring(inicio - 1, fim - inicio + 1);
}
