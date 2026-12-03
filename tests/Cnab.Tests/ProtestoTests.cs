namespace Cnab.Tests;

using Cnab.Layouts.Cnab240;
using Cnab.Layouts.Cnab400;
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

    // ------------------------------------------------------------------
    // "Não protestar". Antes saía '0', fora do domínio C026 (e, no BB, um
    // código ausente em carteira 31 ou 11/17 vinculada vira "Protesto em 3
    // dias úteis", segundo as Particularidades 36.3P).
    // ------------------------------------------------------------------

    // TipoProtesto.Nenhum: '3' na C026, no BB, no Itaú (nota 18) e no
    // Sicredi; '0' no Santander (nota 25). Prazo zerado: BB 37.3P "Para código
    // '3' preencher com Zeros"; Sicredi 37.3P "00" para o código 3.
    [Theory]
    [InlineData(1, "3")]
    [InlineData(33, "0")]
    [InlineData(104, "3")]
    [InlineData(208, "3")]
    [InlineData(237, "3")]
    [InlineData(341, "3")]
    [InlineData(748, "3")]
    [InlineData(756, "3")]
    public void Nenhum_CodigoNaoProtestarEPrazoZerado(int banco, string codigo)
    {
        var p = SegmentoP(banco, new Protesto { Tipo = TipoProtesto.Nenhum, Dias = 10 });

        Assert.Equal(codigo, Pos(p, 221, 221));
        Assert.Equal("00", Pos(p, 222, 223));
    }

    // Sem Protesto no título: o Itaú tem '0' = sem instrução (nota 18), que
    // deixa valer a instrução cadastrada na conta; o Santander tem '0' = não
    // protestar (nota 25). Nos demais o domínio não tem "sem instrução", e a
    // falta de protesto vira '3' (não protestar).
    [Theory]
    [InlineData(1, "3")]
    [InlineData(33, "0")]
    [InlineData(104, "3")]
    [InlineData(208, "3")]
    [InlineData(237, "3")]
    [InlineData(341, "0")]
    [InlineData(748, "3")]
    [InlineData(756, "3")]
    public void SemProtesto_CodigoDoDominio(int banco, string codigo)
    {
        var p = SegmentoP(banco, null);

        Assert.Equal(codigo, Pos(p, 221, 221));
        Assert.Equal("00", Pos(p, 222, 223));
    }

    // ------------------------------------------------------------------
    // Protestar dias corridos: '1' em todos os domínios, prazo em 222-223.
    // ------------------------------------------------------------------
    [Theory]
    [InlineData(1)]
    [InlineData(33)]
    [InlineData(104)]
    [InlineData(208)]
    [InlineData(237)]
    [InlineData(341)]
    [InlineData(748)]
    [InlineData(756)]
    public void ProtestarDiasCorridos_Codigo1EPrazo(int banco)
    {
        var p = SegmentoP(banco, new Protesto { Tipo = TipoProtesto.ProtestarDiasCorridos, Dias = 10 });

        Assert.Equal("1", Pos(p, 221, 221));
        Assert.Equal("10", Pos(p, 222, 223));
    }

    // BB 37.3P: "Para código '1' – é possível, de 6 a 29 dias, 35º, 40º, dia
    // corrido".
    [Theory]
    [InlineData(6)]
    [InlineData(29)]
    [InlineData(35)]
    [InlineData(40)]
    public void BB_ProtestarDiasCorridos_PrazosAceitos(int dias)
    {
        var p = SegmentoP(1, new Protesto { Tipo = TipoProtesto.ProtestarDiasCorridos, Dias = dias });

        Assert.Equal("1", Pos(p, 221, 221));
        Assert.Equal(dias.ToString("00", System.Globalization.CultureInfo.InvariantCulture), Pos(p, 222, 223));
    }

    [Theory]
    [InlineData(5)]
    [InlineData(30)]
    [InlineData(45)]
    public void BB_ProtestarDiasCorridos_PrazoForaDoManual_Rejeitado(int dias)
    {
        var erro = Assert.Throws<ArgumentException>(() =>
            SegmentoP(1, new Protesto { Tipo = TipoProtesto.ProtestarDiasCorridos, Dias = dias }));
        Assert.Contains("6 a 29", erro.Message, StringComparison.Ordinal);
    }

    // Sicredi, portal 37.3P: prazo 03 ou 04 significa dias úteis; acima de 04,
    // dias corridos. Um pedido em dias corridos com 3 ou 4 dias mudaria de
    // sentido no banco.
    [Theory]
    [InlineData(TipoProtesto.ProtestarDiasCorridos, 3)]
    [InlineData(TipoProtesto.ProtestarDiasCorridos, 4)]
    [InlineData(TipoProtesto.NegativarDiasCorridos, 4)]
    public void Sicredi_Prazo3ou4DiasCorridos_Rejeitado(TipoProtesto tipo, int dias)
    {
        var erro = Assert.Throws<ArgumentException>(() => SegmentoP(748, new Protesto { Tipo = tipo, Dias = dias }));
        Assert.Contains("dias úteis", erro.Message, StringComparison.Ordinal);
    }

    // ------------------------------------------------------------------
    // Negativação. Antes saía '9' (cancelamento de protesto automático).
    // ------------------------------------------------------------------

    // '8' = negativação sem protesto na C026, no BB (36.3P) e no Sicredi
    // (36.3P "8 - Negativar automaticamente"). BB 37.3P: código 8 com
    // movimento 01, "preencher de 01 a 99 dias".
    [Theory]
    [InlineData(1)]
    [InlineData(104)]
    [InlineData(208)]
    [InlineData(237)]
    [InlineData(748)]
    [InlineData(756)]
    public void Negativar_Codigo8EPrazo(int banco)
    {
        var p = SegmentoP(banco, new Protesto { Tipo = TipoProtesto.NegativarDiasCorridos, Dias = 15 });

        Assert.Equal("8", Pos(p, 221, 221));
        Assert.Equal("15", Pos(p, 222, 223));
    }

    // Itaú nota 18: '7' = negativar dias corridos. O '8' do Itaú é "não
    // negativar", o contrário do '8' da FEBRABAN.
    [Fact]
    public void Itau_Negativar_Codigo7()
    {
        var p = SegmentoP(341, new Protesto { Tipo = TipoProtesto.NegativarDiasCorridos, Dias = 15 });

        Assert.Equal("7", Pos(p, 221, 221));
        Assert.Equal("15", Pos(p, 222, 223));
    }

    // Santander nota 25 não tem código de negativação.
    [Fact]
    public void Santander_Negativar_Rejeitado()
    {
        var erro = Assert.Throws<ArgumentException>(() =>
            SegmentoP(33, new Protesto { Tipo = TipoProtesto.NegativarDiasCorridos, Dias = 15 }));
        Assert.Contains("nota 25", erro.Message, StringComparison.Ordinal);
    }

    // Os golden files 240 não têm protesto. O byte 221 do segmento P foi
    // editado à mão de '0' para '3' (C026 "Não Protestar") onde o domínio não
    // tem '0'; Santander ('0' = não protestar, nota 25) e Itaú ('0' = sem
    // instrução, nota 18) ficam com '0'. Prazo 222-223 segue "00".
    [Theory]
    [InlineData("001_cobranca_240.rem", "300")]
    [InlineData("bb_cobranca.rem", "300")]
    [InlineData("033_cobranca_240.rem", "000")]
    [InlineData("104_cobranca_240.rem", "300")]
    [InlineData("208_cobranca_240.rem", "300")]
    [InlineData("237_cobranca_240.rem", "300")]
    [InlineData("341_cobranca_240.rem", "000")]
    [InlineData("748_cobranca_240.rem", "300")]
    [InlineData("756_cobranca_240.rem", "300")]
    public void Golden240_SemProtesto_ByteDoManual(string arquivo, string esperado)
    {
        var linhas = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Golden", arquivo)).Split("\r\n");
        var p = linhas.Single(l => l.Length == 240 && l[7] == '3' && l[13] == 'P');
        Assert.Equal(esperado, p.Substring(220, 3));
    }

    // ==================================================================
    // CNAB 400: instruções de protesto no registro de transação.
    // ==================================================================

    // Itaú CNAB 400 (jan/2017), nota 11: 34 "PROTESTAR APÓS XX DIAS
    // CORRIDOS DO VENCIMENTO", 66 "ENTRADA EM NEGATIVAÇÃO EXPRESSA", 10 "NÃO
    // PROTESTAR"; obs. (A): "Informar a quantidade de dias nas posições 392 a
    // 393", usada "para as instruções de negativação expressa e protesto".
    // Antes o prazo ia para 392-393 mas a instrução ficava em branco: o
    // pedido de protesto se perdia.
    [Theory]
    [InlineData(TipoProtesto.ProtestarDiasCorridos, 10, "34", "10")]
    [InlineData(TipoProtesto.NegativarDiasCorridos, 15, "66", "15")]
    [InlineData(TipoProtesto.Nenhum, 10, "10", "00")]
    public void Itau400_InstrucaoEPrazo(TipoProtesto tipo, int dias, string instrucao, string prazo)
    {
        var d = Detalhe400(341, new Protesto { Tipo = tipo, Dias = dias });

        Assert.Equal(instrucao, Pos(d, 157, 158));
        Assert.Equal(prazo, Pos(d, 392, 393));
    }

    // Sem protesto no título: a instrução segue em branco (a nota 11 não tem
    // código "00"; o golden 341_cobranca_400.rem tem brancos) e o prazo zerado.
    [Fact]
    public void Itau400_SemProtesto_InstrucaoEmBranco()
    {
        var d = Detalhe400(341, null);

        Assert.Equal("  ", Pos(d, 157, 158));
        Assert.Equal("00", Pos(d, 392, 393));
    }

    // Bradesco 400: o manual (4008.524.0121) deu HTTP 403 em 2026-12-03. A
    // fonte é a implementação laravel-boleto (Cnab400/Banco/Bradesco.php):
    // 157-158 = '06' (INSTRUCAO_PROTESTAR_XX) e 159-160 = dias, ou '00'/'00'
    // sem instrução. Antes saía '06' para qualquer Protesto (inclusive
    // Nenhum, negativar e cancelar) e o prazo não era gravado.
    [Theory]
    [InlineData(TipoProtesto.ProtestarDiasCorridos, "0610")]
    [InlineData(TipoProtesto.Nenhum, "0000")]
    public void Bradesco400_InstrucaoEPrazo(TipoProtesto tipo, string esperado)
    {
        var d = Detalhe400(237, new Protesto { Tipo = tipo, Dias = 10 });

        Assert.Equal(esperado, Pos(d, 157, 160));
    }

    // Sicredi 400: protesto '06' + dias em 157-160 (BoletoNetCore e
    // laravel-boleto). Portal Sicredi 240, 36.3P: "Não é possível protestar e
    // negativar um título ao mesmo tempo". Antes negativar gravava também o
    // protesto. Os campos de negativação 193-196 vêm da leitura original do
    // manual CNAB 400 v2.1 (HTTP 403 em 2026-12-03, não reconferido); a
    // asserção independente aqui é só 157-160 zerado.
    [Theory]
    [InlineData(TipoProtesto.ProtestarDiasCorridos, "0610", "0000")]
    [InlineData(TipoProtesto.NegativarDiasCorridos, "0000", "0610")]
    [InlineData(TipoProtesto.Nenhum, "0000", "0000")]
    public void Sicredi400_ProtestoOuNegativacaoNuncaOsDois(TipoProtesto tipo, string protesto, string negativacao)
    {
        var d = Detalhe400(748, new Protesto { Tipo = tipo, Dias = 10 });

        Assert.Equal(protesto, Pos(d, 157, 160));
        Assert.Equal(negativacao, Pos(d, 193, 196));
    }

    // Tipos sem código no CNAB 400 de cada banco: rejeitar em vez de gravar
    // outra coisa. Cancelamento é ocorrência (Itaú 18 sustar protesto; BB
    // comandos), não instrução de entrada. Bradesco: sem manual, nenhuma
    // fonte para negativação. Inter V2.2: 157-159 "Campo em branco", sem
    // campo de protesto. BB nota 09: só protesto e "07" não protestar.
    [Theory]
    [InlineData(1, TipoProtesto.NegativarDiasCorridos)]
    [InlineData(1, TipoProtesto.CancelarInstrucao)]
    [InlineData(237, TipoProtesto.NegativarDiasCorridos)]
    [InlineData(237, TipoProtesto.CancelarInstrucao)]
    [InlineData(341, TipoProtesto.CancelarInstrucao)]
    [InlineData(748, TipoProtesto.CancelarInstrucao)]
    [InlineData(77, TipoProtesto.ProtestarDiasCorridos)]
    [InlineData(77, TipoProtesto.NegativarDiasCorridos)]
    [InlineData(77, TipoProtesto.CancelarInstrucao)]
    public void Cnab400_TipoSemCodigo_Rejeitado(int banco, TipoProtesto tipo)
    {
        Assert.Throws<ArgumentException>(() => Detalhe400(banco, new Protesto { Tipo = tipo, Dias = 10 }));
    }

    // Inter: não protestar não precisa de campo; o arquivo sai como antes.
    [Fact]
    public void Inter400_Nenhum_Aceito()
    {
        var d = Detalhe400(77, new Protesto { Tipo = TipoProtesto.Nenhum, Dias = 10 });

        Assert.Equal("   ", Pos(d, 157, 159));
    }

    private static string Detalhe400(int banco, Protesto? protesto)
    {
        var remessa = Milestone3Fixtures.Remessa400(Bancos.Obter(banco));
        remessa = remessa with { Titulos = [remessa.Titulos[0] with { Protesto = protesto }] };
        return GeradorRemessa400.GerarLinhas(remessa)[1];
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
