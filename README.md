# Cnab.NET

[![NuGet Cnab](https://img.shields.io/nuget/v/Cnab.svg?label=Cnab)](https://www.nuget.org/packages/Cnab)
[![NuGet Cnab.Cli](https://img.shields.io/nuget/v/Cnab.Cli.svg?label=Cnab.Cli)](https://www.nuget.org/packages/Cnab.Cli)

**Cnab.NET** é uma biblioteca .NET e a ferramenta `cnab` para gerar arquivos
CNAB de remessa e ler retornos (CNAB 240 e CNAB 400) de cobrança e pagamentos
dos principais bancos brasileiros.

### Matriz de suporte

Cada "sim" tem ao menos um teste, listado por célula em
[docs/layouts.md](docs/layouts.md#matriz-de-suporte-e-testes-2026-12).

| Banco | Código | 240 cobrança remessa | 240 cobrança retorno | 240 pagamento remessa | 240 pagamento retorno | 400 remessa | 400 retorno |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Banco do Brasil | 001 | sim | sim | sim | sim¹ | sim (convênio de 7 dígitos) | sim (CBR643, convênio de 7 dígitos) |
| Santander | 033 | sim | sim (H7815) | sim | não verificado¹ | **não** | **não** |
| Caixa Econômica Federal | 104 | sim | sim (SIGCB) | sim | não verificado¹ | **não** | **não** |
| Bradesco | 237 | sim | sim³ | sim | não verificado¹ | sim⁴ | sim⁴ |
| Itaú | 341 | sim | sim | sim | não verificado¹ | sim | sim |
| Sicredi | 748 | sim | sim³ | sim | não verificado¹ | sim⁴ | sim⁴ |
| Sicoob | 756 | sim | não verificado² | sim | não verificado¹ | **não** | **não** |
| Banco Inter | 077 | **não** | **não** | sim | sim¹ (ocorrências) | sim | sim |
| BTG Pactual | 208 | sim | sim³ | não verificado⁵ | não verificado¹ | **não** | **não** |

**Não suportado:** CNAB 400 de Santander, Caixa e Sicoob. Bancos fora da matriz
incluem Banrisul (041), Safra (422), Banco do Nordeste (004),
Cresol (133), Daycoval (707) e Unicred/Cecred; impressão de boleto (HTML/PDF,
boleto híbrido com QR Pix); alvo `netstandard2.0`. Para gerar o boleto em si,
use o [BoletoNetCore](https://github.com/BoletoNet/BoletoNetCore). O que está
planejado está em [Roadmap](#roadmap).

1. O leitor lê os segmentos A, J, O e Z nas posições FEBRABAN V10.9 e
   interpreta as ocorrências pela tabela G059. Os testes usam linhas
   sintéticas nessas posições com o código do Banco do Brasil (e do Inter,
   só ocorrências); nenhum manual de retorno de pagamentos por banco foi
   conferido.
2. O leitor aplica o segmento T FEBRABAN; as posições não foram conferidas no
   manual do banco nesta revisão.
3. Testado com o segmento T no layout FEBRABAN; o manual CNAB 240 do banco
   não pôde ser aberto nesta revisão.
4. Os campos comuns de Bradesco e Sicredi foram comparados com BoletoNetCore.
   O portal oficial do Sicredi também confirma o tipo e a escala de juros.
   Consulte a [auditoria](docs/AUDIT-CODEX-2026-12.md) para a cobertura por fonte.
5. O gerador produz o lote, mas não há manual de pagamentos do BTG citado.

Não é um protótipo: sem stubs, sem `NotImplementedException` e sem testes
desativados. As posições de layout e os algoritmos vêm de **manuais oficiais
citados no código e em [docs/layouts.md](docs/layouts.md)**; o que não pôde
ser conferido no manual está marcado como tal, em vez de adivinhado.

## Requisitos e compilação

- SDK .NET **10** para desenvolvimento; o CI valida **.NET 8 e 10** em
  Ubuntu, Windows e macOS.
- A biblioteca e a CLI multi-alvejam `net8.0` e `net10.0`. `netstandard2.0`
  foi avaliado e descartado porque a API usa `DateOnly` (o SPEC permite
  descartá-lo quando isso preserva a superfície pública).

```bash
dotnet restore Cnab.slnx
dotnet build Cnab.slnx -c Release                 # warnings são erros
dotnet test tests/Cnab.Tests -c Release           # xUnit + FsCheck + Verify
dotnet format Cnab.slnx --verify-no-changes       # lint
```

## Instalação

Os pacotes estão no NuGet: [`Cnab`](https://www.nuget.org/packages/Cnab)
(biblioteca) e [`Cnab.Cli`](https://www.nuget.org/packages/Cnab.Cli)
(ferramenta `cnab`).

```bash
dotnet add package Cnab
dotnet tool install --global Cnab.Cli   # comando: cnab
```

Para testar mudanças ainda não publicadas, gere o pacote a partir do código:

```bash
git clone https://github.com/hadagalberto/cnab-dotnet.git
cd cnab-dotnet
dotnet pack src/Cnab -c Release -o ./artifacts      # gera Cnab.0.1.0.nupkg (+ .snupkg)

# no seu projeto:
dotnet add package Cnab --version 0.1.0 --source /caminho/para/cnab-dotnet/artifacts
```

Também funciona referenciar o projeto diretamente
(`dotnet add reference /caminho/para/cnab-dotnet/src/Cnab/Cnab.csproj`).
[examples/Consumer](examples/Consumer) mostra um projeto que consome o pacote
local; o CI o executa a cada push depois de `dotnet pack`.

## Biblioteca: gerar uma remessa CNAB 400

Exemplo completo (compila com `Cnab` referenciado):

```csharp
using Cnab.Arquivo;
using Cnab.Layouts.Cnab400;
using Cnab.Modelo;

var banco = Bancos.Bradesco;
var conta = new ContaBancaria
{
    Banco = banco,
    Agencia = "0057",
    Conta = "12345",
    DvConta = "7",
};
var cedente = new Cedente
{
    Nome = "EMPRESA TESTE LTDA",
    Documento = new DocumentoFiscal(DocumentoFiscal.CnpjExemplo),
    Conta = conta,
};
var titulo = new Titulo
{
    NossoNumero = "98712345",
    NumeroDocumento = "NF000001",
    Especie = EspecieDocumento.DuplicataMercantilIndicacao,
    DataEmissao = new DateOnly(2026, 11, 20),
    DataVencimento = new DateOnly(2026, 12, 20),
    Valor = 1500.50m,
    Carteira = "19",
    Pagador = new Pagador
    {
        Nome = "PAGADOR TESTE LTDA",
        Documento = new DocumentoFiscal(DocumentoFiscal.CpfExemplo),
    },
};
var remessa = new Remessa400
{
    Banco = banco,
    Cedente = cedente,
    NumeroSequencialArquivo = 1,
    DataGeracao = new DateOnly(2026, 11, 20),
    CodigoBeneficiario = "00623",
    Titulos = [titulo],
};
var conteudo = GeradorRemessa400.Gerar(remessa); // CRLF por padrão
File.WriteAllBytes("remessa.rem", CnabEncoding.Latin1.GetBytes(conteudo));

// Ou direto no arquivo, sem montar a string inteira:
using (var escritor = CnabEncoding.AbrirEscritor("remessa.rem"))
{
    GeradorRemessa400.Gerar(remessa, escritor);
}
```

Para CNAB 240, use `Remessa240`, `LoteCobranca` e
`GeradorRemessa240.Gerar`. Os trailers (quantidades e somatórias) são
calculados automaticamente.

## Biblioteca: ler um retorno

```csharp
using Cnab.Arquivo;
using Cnab.Layouts.Cnab240;
using Cnab.Layouts.Cnab400;

// Arquivos CNAB são Latin-1: File.ReadAllText sem codificação lê como UTF-8
// e corrompe os acentos. CnabEncoding abre em Latin-1 e descarta um BOM UTF-8.
using (var leitor = CnabEncoding.AbrirLeitor("retorno.ret"))
{
    // LerItens devolve um item por vez, sem guardar o arquivo em memória.
    foreach (var item in LeitorRetorno400.LerItens(leitor))
    {
        Console.WriteLine($"{item.NossoNumero}: {item.Ocorrencia?.Descricao} — {item.Valores?.ValorPago}");
    }
}

using (var leitor = CnabEncoding.AbrirLeitor("retorno240.ret"))
{
    var retorno240 = LeitorRetorno240.Ler(leitor);
    foreach (var lote in retorno240.Lotes)
    {
        foreach (var item in lote.Itens)
        {
            Console.WriteLine($"{item.Titulo?.NossoNumero}: {item.Ocorrencia?.Codigo}");

            // Retorno de pagamentos (segmentos A, J e O, com a autenticação do Z).
            if (item.Pagamento is { } pagamento)
            {
                Console.WriteLine(
                    $"{pagamento.SeuNumero}: {pagamento.ValorReal} em {pagamento.DataEfetivacao} ({pagamento.Autenticacao})");
            }
        }
    }
}
```

`EscreverLinhas` preserva o conteúdo e a ordem dos registros. Para reconstruir
os bytes, use Latin-1, os delimitadores originais e a mesma opção de
delimitador final. A leitura de arquivo descarta um BOM inicial.

## CLI `cnab`

A ferramenta é um dotnet tool (`Cnab.Cli`, comando `cnab`), instalado com
`dotnet tool install --global Cnab.Cli`. Para rodar a partir do código, como o
projeto é multi-alvo, ao usar `dotnet run` informe o framework:

```bash
# Validar line lengths, tipos de registro, campos e totais de trailer:
dotnet run --project src/Cnab.Cli --framework net10.0 -- \
  validate tests/Cnab.Tests/Golden/341_cobranca_400.rem

# Parsear retorno em JSON (ou texto legível, sem --json):
dotnet run --project src/Cnab.Cli --framework net10.0 -- \
  parse tests/Cnab.Tests/Golden/341_cobranca_400.ret --json

# Inspecionar campo a campo, com posições e valores:
dotnet run --project src/Cnab.Cli --framework net10.0 -- \
  inspect tests/Cnab.Tests/Golden/341_cobranca_400.rem --bank 341

# Gerar remessa a partir do JSON de exemplo:
dotnet run --project src/Cnab.Cli --framework net10.0 -- \
  generate examples/titulos.json --bank 237 --layout 400 --output remessa.rem
```

Para instalar a ferramenta gerada a partir do código (sem publicar nada):

```bash
dotnet pack src/Cnab.Cli -c Release -o ./.tools
dotnet tool install --tool-path ./.local --add-source ./.tools Cnab.Cli
./.local/cnab --help
```

`generate` aceita `--layout 240|400`, exige `--bank`, grava em Latin-1 com
CRLF (ou `--lf`) e escreve no stdout quando `--output` não é informado. Com
`--output`, o arquivo é gravado num temporário e só então movido para o
destino; um arquivo existente não é substituído sem `--force` (código 1).

O JSON de entrada segue [examples/titulos.json](examples/titulos.json):

- raiz: `dataGeracao`, `horaGeracao`, `numeroSequencialArquivo`,
  `numeroRemessa`, `convenio` (no BB 400, o convênio de 7 dígitos),
  `codigoBeneficiario`, `codigoProduto`, `carteiraBb` e `variacaoCarteiraBb`;
- `cedente`: nome, documento, agência, conta, DVs e `dadosCooperativa`
  (`cooperativa`, `posto`, `codigoBeneficiario`, `codigoCliente`; exigido por
  Sicredi e Sicoob 240 para o DV do nosso número);
- `titulos[]`: nosso número, documento, espécie, datas, valor, carteira,
  pagador com endereço e, opcionais, `juros` (`tipo`, `valor`, `dataInicio`),
  `multa` (`tipo`, `valor`, `dataInicio`), `desconto` (`valor`,
  `dataLimite`), `abatimento`, `protesto` (`tipo`, `dias`),
  `sacadorAvalista` (`nome`, `documento`) e `instrucoes`.

Campos ausentes ou inválidos produzem erro com código de saída 1; argumentos
inválidos, código 2. Ainda não há um JSON Schema publicado.

A CLI aceita JSON de até 64 MiB em `generate`. `validate`, `inspect` e
`parse` aceitam até 999.999 registros com no máximo 400 posições cada.

## Testes

- **Vetores oficiais** — exemplos resolvidos dos manuais (DV por banco,
  código de barras, linha digitável e fator de vencimento).
- **Golden files** — remessas e retornos byte-exatos por banco/layout, com
  CRLF preservado (`.gitattributes`).
- **Propriedades (FsCheck)** — em **todos** os layouts implementados: linhas
  com comprimento exato (240/400), `parse(write(x)) == x` para retornos e
  totais de trailer iguais às somas dos modelos.
- **CLI** — validação com vetores válidos e inválidos, JSON de retorno,
  inspeção e geração com saída byte-exata.
- **Verificação cruzada** — `tests/Cnab.CrossCheck.Tests` gera o mesmo título
  com esta biblioteca e com o BoletoNetCore 3.0.1.562 (só no projeto de
  testes) e compara os campos que as duas implementam, em 240 (BB, Santander,
  Caixa, Bradesco, Itaú, Sicredi, Sicoob) e 400 (BB, Bradesco, Itaú,
  Sicredi). Cada diferença aceita está listada com o motivo em
  `Comparador.Excecoes`; os valores esperados dos testes vêm dos manuais, não
  do BoletoNetCore.
- **Desempenho** — `DesempenhoLeitorRealTests` lê 999.999 linhas de um
  retorno Itaú CNAB 400 com o leitor real (`LeitorRetorno400.LerItens`):
  cerca de 1,1 s e 2,0 KB alocados por linha (net10.0, Release; a própria
  linha de 400 posições já ocupa 824 bytes como string .NET). Antes desta
  versão, `Ler(string)` alocava cerca de 3,3 KB por linha. Um teste separado
  analisa 1.000.000 de registros CNAB 240 com o motor de registros, sem o
  leitor de retorno. Defina `CNAB_VERIFICAR_TEMPO=1` para aplicar o limite de
  60 s aos dois testes de desempenho.
- **Hardening (marco 5)** — BOM UTF-8, CR solto, caminhos vazios/com acentos,
  `--output` inválido, banco não suportado, hora inválida, numérico com espaço,
  trailer ausente e 1.000 títulos; amostras de retorno cobrem todas as famílias
  de ocorrência. O checklist executado está em
  [docs/SPEC-CHECKLIST.md](docs/SPEC-CHECKLIST.md).

## Benchmarks

```bash
dotnet run --project benchmarks/Cnab.Benchmarks -c Release
```

Inclui `MotorDeRegistros` (1.000 e 100.000 linhas), `ParseUmMilhao`, que
mede o motor de registros em 1.000.000 de registros de 240 posições, e
`LeitorRetornoReal.LeitorRetorno400_1M`, que mede o leitor de retorno real em
999.999 linhas (medido: 1,06 s e 1,86 GB alocados no total).

## Roadmap

Fora desta versão, em ordem de prioridade (nada disso está implementado):

1. CNAB 400 de Santander, Caixa e Sicoob.
2. Conferir nos manuais o segmento T de retorno de Sicoob e o retorno
   de pagamentos por banco.
3. Bancos Banrisul, Safra, Banco do Nordeste, Cresol, Daycoval e
   Unicred/Cecred.
4. JSON Schema para a entrada de `cnab generate`, validado no CI.
5. Impressão de boleto (HTML/PDF, QR Pix) — hoje, use o BoletoNetCore.

## Licença

MIT — [LICENSE](LICENSE). Os pacotes `Cnab` e `Cnab.Cli` são publicados no
NuGet pelo workflow de release (`.github/workflows/release.yml`) a cada tag `v*`.
