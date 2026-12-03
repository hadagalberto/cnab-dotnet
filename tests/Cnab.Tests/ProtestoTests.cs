namespace Cnab.Tests;

using Cnab.Layouts.Cnab240;
using Cnab.Modelo;
using Xunit;

/// <summary>
/// Código e prazo de protesto/negativação na remessa CNAB 240 (segmento P,
/// 36.3P na posição 221 e 37.3P em 222-223). Os valores esperados vêm dos
/// manuais citados em cada teste, nunca da saída desta biblioteca.
/// </summary>
/// <remarks>
/// Fontes (ver docs/layouts.md):
/// <list type="bullet">
/// <item>FEBRABAN 240 V10.9, nota C026 (p. 151): '1' protestar dias corridos,
/// '2' dias úteis, '3' não protestar, '4'/'5' fim falimentar, '8' negativação
/// sem protesto, '9' cancelamento protesto automático "(somente válido p/
/// Código Movimento Remessa = '31')". C027: número de dias.</item>
/// <item>BB, Particularidades CNAB 240, 36.3P: "O Banco do Brasil trata
/// somente os códigos '1' […], '2' […], e '3' – Não protestar"; mais
/// "Negativação 8 = Negativação Sem Protesto". 37.3P: código 1 de 6 a 29 dias,
/// 35º ou 40º dia corrido; código 3 "preencher com Zeros"; código 8 de 01 a
/// 99 dias.</item>
/// <item>Santander H7815 V6, nota 25: 0 não protestar, 1 dias corridos,
/// 2 dias úteis, 3 utilizar perfil beneficiário, 9 cancelamento de protesto
/// automático. Não há código de negativação.</item>
/// <item>Itaú, Cobrança FEBRABAN 240 (jan/2017), nota 18: 0 sem instrução,
/// 1 protestar dias corridos, 2 dias úteis, 3 não protestar, 7 negativar dias
/// corridos, 8 não negativar. Não há código de cancelamento.</item>
/// <item>Sicredi, portal "CNAB 240 — Cobrança", 36.3P: 1 protestar
/// automaticamente, 3 não protestar/não negativar, 8 negativar
/// automaticamente, 9 cancelar protesto automático/cancelar negativação;
/// 37.3P: 03 a 99 para 1 e 8, 00 para 3.</item>
/// <item>CAIXA, Bradesco, Sicoob e BTG: manuais de cobrança 240 não
/// acessíveis em 2026-12-03 (redirecionamento, HTTP 403 ou só pagamentos);
/// valem a C026 da FEBRABAN e a BoletoNetCore 3.0.1.562 (NaoProtestar = '3',
/// ProtestarDiasCorridos = '1').</item>
/// </list>
/// </remarks>
public class ProtestoTests
{
    // ------------------------------------------------------------------
    // CancelarInstrucao. Antes saía '2' (protestar dias úteis): um pedido de
    // cancelamento mandava o banco protestar.
    // ------------------------------------------------------------------

    // Santander nota 25 e Sicredi 36.3P têm o código 9 sem condição de
    // movimento. Prazo zerado: não há protesto a contar.
    [Theory]
    [InlineData(33)]
    [InlineData(748)]
    public void Cancelar_Santander_Sicredi_Codigo9(int banco)
    {
        var p = SegmentoP(banco, Cancelar());

        Assert.Equal("9", Pos(p, 221, 221));
        Assert.Equal("00", Pos(p, 222, 223));
    }

    // C026: '9' "somente válido p/ Código Movimento Remessa = '31'"
    // (alteração de outros dados). Bancos sem manual próprio acessível
    // seguem a FEBRABAN.
    [Theory]
    [InlineData(104)]
    [InlineData(208)]
    [InlineData(237)]
    [InlineData(756)]
    public void Cancelar_Febraban_Movimento31_Codigo9(int banco)
    {
        var p = Linha(Remessa(banco, Cancelar(), movimento: 31), 'P');

        Assert.Equal("9", Pos(p, 221, 221));
        Assert.Equal("00", Pos(p, 222, 223));
    }

    [Theory]
    [InlineData(104)]
    [InlineData(208)]
    [InlineData(237)]
    [InlineData(756)]
    public void Cancelar_Febraban_OutroMovimento_Rejeitado(int banco)
    {
        var erro = Assert.Throws<ArgumentException>(() => SegmentoP(banco, Cancelar()));
        Assert.Contains("31", erro.Message, StringComparison.Ordinal);
    }

    // BB (36.3P trata só 1, 2, 3 e 8) e Itaú (nota 18 não tem cancelamento):
    // o cancelamento é um código de movimento, não um código de protesto.
    [Theory]
    [InlineData(1)]
    [InlineData(341)]
    public void Cancelar_BB_Itau_Rejeitado(int banco)
    {
        var erro = Assert.Throws<ArgumentException>(() => SegmentoP(banco, Cancelar()));
        Assert.Contains("movimento", erro.Message, StringComparison.Ordinal);
    }

    private static Protesto Cancelar() => new() { Tipo = TipoProtesto.CancelarInstrucao, Dias = 0 };

    private static Remessa240 Remessa(int banco, Protesto? protesto, int movimento = 1)
    {
        var remessa = Milestone3Fixtures.Remessa240(Bancos.Obter(banco));
        return remessa with
        {
            Opcoes = remessa.Opcoes with { CodigoMovimentoRemessa = movimento },
            LotesCobranca = [remessa.LotesCobranca[0] with
            {
                Titulos = [remessa.LotesCobranca[0].Titulos[0] with { Protesto = protesto }],
            }],
        };
    }

    private static string SegmentoP(int banco, Protesto? protesto) => Linha(Remessa(banco, protesto), 'P');

    private static string Linha(Remessa240 remessa, char segmento) =>
        GeradorRemessa240.GerarLinhas(remessa).Single(l => l[7] == '3' && l[13] == segmento);

    private static string Pos(string linha, int inicio, int fim) => linha.Substring(inicio - 1, fim - inicio + 1);
}
