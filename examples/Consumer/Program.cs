// Exemplo de consumo do pacote Cnab (plano de melhorias 2026-12, item 7).
// Gera uma remessa CNAB 400 do Itaú com dados fictícios e confere o
// resultado; sai com código 1 se algo estiver errado.
using System.Text;
using Cnab.Layouts.Cnab400;
using Cnab.Modelo;

var banco = Bancos.Itau;
var cedente = new Cedente
{
    Nome = "EMPRESA TESTE LTDA",
    Documento = new DocumentoFiscal(DocumentoFiscal.CnpjExemplo),
    Conta = new ContaBancaria { Banco = banco, Agencia = "0057", Conta = "12345", DvConta = "7" },
};
var titulo = new Titulo
{
    NossoNumero = "12345678",
    NumeroDocumento = "NF000001",
    Especie = EspecieDocumento.DuplicataMercantilIndicacao,
    DataEmissao = new DateOnly(2026, 11, 20),
    DataVencimento = new DateOnly(2026, 12, 20),
    Valor = 1500.50m,
    Carteira = "109",
    Pagador = new Pagador
    {
        Nome = "PAGADOR TESTE LTDA",
        Documento = new DocumentoFiscal(DocumentoFiscal.CpfExemplo),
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
var remessa = new Remessa400
{
    Banco = banco,
    Cedente = cedente,
    NumeroSequencialArquivo = 1,
    DataGeracao = new DateOnly(2026, 11, 20),
    Titulos = [titulo],
};

var linhas = GeradorRemessa400.GerarLinhas(remessa);
var conteudo = GeradorRemessa400.Gerar(remessa);
var bytes = Encoding.Latin1.GetBytes(conteudo);
Console.WriteLine($"{linhas.Count} registros, {bytes.Length} bytes");

// Itaú CNAB 400: CPF do pagador com zeros à esquerda em 221-234.
var detalhe = linhas.First(l => l[0] == '1');
if (linhas.Any(l => l.Length != 400) || detalhe.Substring(220, 14) != "00011144477735")
{
    Console.Error.WriteLine("Remessa inesperada.");
    return 1;
}

return 0;
