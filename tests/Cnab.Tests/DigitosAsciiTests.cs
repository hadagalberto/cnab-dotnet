namespace Cnab.Tests;

using Cnab.Bancos;
using Cnab.Layouts.Cnab400;
using Cnab.Modelo;
using Xunit;

/// <summary>
/// Campos CNAB numéricos aceitam só os dígitos ASCII 0-9. <c>char.IsDigit</c>
/// também aceita dígitos de outros sistemas de escrita (por exemplo
/// "０３１２" em largura total ou "٠٣١٢" árabe-índicos), que passavam pela
/// validação e depois eram descartados ou gravados como outra coisa.
/// </summary>
public class DigitosAsciiTests
{
    // "0312" em dígitos de largura total (U+FF10-U+FF19).
    private const string AgenciaLarguraTotal = "０３１２";

    // "70000000" em dígitos árabe-índicos (U+0660-U+0669).
    private const string CepArabeIndico = "٧٠٠٠٠٠٠٠";

    [Fact]
    public void ContaBancaria_RejeitaAgenciaComDigitosNaoAscii()
    {
        var conta = new ContaBancaria { Banco = Bancos.Bradesco, Agencia = AgenciaLarguraTotal, Conta = "12345" };

        Assert.Throws<InvalidOperationException>(conta.Validar);
    }

    [Fact]
    public void ContaBancaria_RejeitaContaComDigitosNaoAscii()
    {
        var conta = new ContaBancaria { Banco = Bancos.Bradesco, Agencia = "0057", Conta = "١٢٣" };

        Assert.Throws<InvalidOperationException>(conta.Validar);
    }

    [Fact]
    public void Remessa400_AgenciaNaoAscii_FalhaEmVezDeGravarAgenciaZerada()
    {
        // Antes: a validação aceitava a agência e o gerador descartava os
        // caracteres não ASCII, gravando a agência 00000 sem aviso.
        var remessa = Milestone3Fixtures.Remessa400(Bancos.Bradesco);
        var comAgenciaNaoAscii = remessa with
        {
            Cedente = remessa.Cedente with
            {
                Conta = remessa.Cedente.Conta with { Agencia = AgenciaLarguraTotal },
            },
        };

        Assert.Throws<InvalidOperationException>(() => GeradorRemessa400.GerarLinhas(comAgenciaNaoAscii));
    }

    [Fact]
    public void Endereco_RejeitaCepComDigitosNaoAscii()
    {
        var endereco = new Endereco
        {
            Logradouro = "RUA A",
            Bairro = "CENTRO",
            Cidade = "BRASILIA",
            Uf = "DF",
            Cep = CepArabeIndico,
        };

        Assert.Throws<InvalidOperationException>(endereco.Validar);
    }

    [Fact]
    public void Bradesco_CampoLivre_RejeitaAgenciaNaoAscii()
    {
        // Antes devolvia um "campo livre" com caracteres fora do charset CNAB.
        Assert.Throws<ArgumentException>(
            () => Bradesco.ComporCampoLivre(AgenciaLarguraTotal, "09", "00317720028", "95279"));
    }

    [Fact]
    public void Caixa_RejeitaBeneficiarioNaoAscii()
    {
        Assert.Throws<ArgumentException>(
            () => Caixa.CalcularDvCodigoBeneficiario("００５５０７"));
    }

    [Fact]
    public void Sicredi_ValidarNossoNumero_RejeitaDigitosNaoAscii()
    {
        // Sem cooperativa, só o formato era conferido, e "٠٧٢٠٠٠٠٣١" passava.
        Assert.Throws<ArgumentException>(
            () => Sicredi.ValidarNossoNumero("٠٧٢٠٠٠٠٣١"));
    }
}
