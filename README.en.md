# Cnab.NET

[![NuGet Cnab](https://img.shields.io/nuget/v/Cnab.svg?label=Cnab)](https://www.nuget.org/packages/Cnab)
[![NuGet Cnab.Cli](https://img.shields.io/nuget/v/Cnab.Cli.svg?label=Cnab.Cli)](https://www.nuget.org/packages/Cnab.Cli)

**Cnab.NET** is a .NET library and the `cnab` tool to generate CNAB remessa
files and parse retorno files (CNAB 240 and CNAB 400) for Brazilian boleto
collection and supplier payments.

### Support matrix

Every "yes" has at least one test, listed per cell in
[docs/layouts.md](docs/layouts.md#matriz-de-suporte-e-testes-2026-12).

| Bank | Code | 240 collection remessa | 240 collection retorno | 240 payment remessa | 240 payment retorno | 400 remessa | 400 retorno |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Banco do Brasil | 001 | yes | yes | yes | yes¹ | yes (7-digit convênio) | yes (CBR643, 7-digit convênio) |
| Santander | 033 | yes | yes (H7815) | yes | not verified¹ | **no** | **no** |
| Caixa Econômica Federal | 104 | yes | yes (SIGCB) | yes | not verified¹ | **no** | **no** |
| Bradesco | 237 | yes | yes³ | yes | not verified¹ | yes⁴ | yes⁴ |
| Itaú | 341 | yes | yes | yes | not verified¹ | yes | yes |
| Sicredi | 748 | yes | yes³ | yes | not verified¹ | yes⁴ | yes⁴ |
| Sicoob | 756 | yes | not verified² | yes | not verified¹ | **no** | **no** |
| Banco Inter | 077 | **no** | **no** | yes | yes¹ (occurrences) | yes | yes |
| BTG Pactual | 208 | yes | yes³ | not verified⁵ | not verified¹ | **no** | **no** |

**Not supported:** CNAB 400 for Santander, Caixa and Sicoob. Banks outside
the matrix include Banrisul (041), Safra (422), Banco do
Nordeste (004), Cresol (133), Daycoval (707) and Unicred/Cecred; boleto
rendering (HTML/PDF, hybrid boleto with a Pix QR code); a `netstandard2.0`
target. To render the boleto itself, use
[BoletoNetCore](https://github.com/BoletoNet/BoletoNetCore). Planned work is
in the [Roadmap](#roadmap).

1. The reader reads segments A, J, O and Z at the FEBRABAN V10.9 positions
   and interprets occurrences with table G059. The tests use synthetic lines
   at those positions with the Banco do Brasil bank code (and Inter's, for
   occurrences only); no bank's payment retorno manual was checked.
2. The reader applies the FEBRABAN segment T; the positions were not checked
   against the bank's manual in this review.
3. Tested with segment T in the FEBRABAN layout; the bank's CNAB 240 manual
   could not be opened in this review.
4. Common Bradesco and Sicredi fields were cross-checked with BoletoNetCore.
   The official Sicredi portal also confirms the interest type and scale.
   See the [audit](docs/AUDIT-CODEX-2026-12.md) for source coverage.
5. The generator writes the lote, but no BTG payments manual is cited.

This is not a toy project: no stubs, no `NotImplementedException`, no skipped
tests. Layout positions and algorithms come from **official manuals cited in
code and in [docs/layouts.md](docs/layouts.md)**; anything that could not be
checked against a manual is marked as such instead of guessed.

## Requirements and build

- .NET SDK **10** for development; CI validates **.NET 8 and 10** on Ubuntu,
  Windows and macOS.
- The library and CLI target `net8.0` and `net10.0`. `netstandard2.0` was
  evaluated and dropped because the public API uses `DateOnly` (the SPEC
  allows dropping it to keep a better API surface).

```bash
dotnet restore Cnab.slnx
dotnet build Cnab.slnx -c Release                 # warnings are errors
dotnet test tests/Cnab.Tests -c Release           # xUnit + FsCheck + Verify
dotnet format Cnab.slnx --verify-no-changes       # lint
```

## Installation

The packages are on NuGet: [`Cnab`](https://www.nuget.org/packages/Cnab)
(library) and [`Cnab.Cli`](https://www.nuget.org/packages/Cnab.Cli)
(the `cnab` tool).

```bash
dotnet add package Cnab
dotnet tool install --global Cnab.Cli   # command: cnab
```

To try unreleased changes, build the package from source:

```bash
git clone https://github.com/hadagalberto/cnab-dotnet.git
cd cnab-dotnet
dotnet pack src/Cnab -c Release -o ./artifacts      # builds Cnab.0.1.0.nupkg (+ .snupkg)

# in your project:
dotnet add package Cnab --version 0.1.0 --source /path/to/cnab-dotnet/artifacts
```

A project reference also works
(`dotnet add reference /path/to/cnab-dotnet/src/Cnab/Cnab.csproj`).
[examples/Consumer](examples/Consumer) is a project that consumes the local
package; CI runs it on every push after `dotnet pack`.

## Library: generate a CNAB 400 remessa

Complete example (compiles with a reference to `Cnab`):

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
var conteudo = GeradorRemessa400.Gerar(remessa); // CRLF by default
File.WriteAllBytes("remessa.rem", CnabEncoding.Latin1.GetBytes(conteudo));

// Or straight to the file, without building the whole string:
using (var escritor = CnabEncoding.AbrirEscritor("remessa.rem"))
{
    GeradorRemessa400.Gerar(remessa, escritor);
}
```

For CNAB 240, use `Remessa240`, `LoteCobranca` and `GeradorRemessa240.Gerar`.
Trailer counts and totals are computed automatically.

## Library: parse a retorno

```csharp
using Cnab.Arquivo;
using Cnab.Layouts.Cnab240;
using Cnab.Layouts.Cnab400;

// CNAB files are Latin-1: File.ReadAllText without an encoding reads UTF-8
// and corrupts accents. CnabEncoding opens Latin-1 and drops a UTF-8 BOM.
using (var leitor = CnabEncoding.AbrirLeitor("retorno.ret"))
{
    // LerItens yields one item at a time without keeping the file in memory.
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

            // Payment retornos (segments A, J and O, with the Z authentication).
            if (item.Pagamento is { } pagamento)
            {
                Console.WriteLine(
                    $"{pagamento.SeuNumero}: {pagamento.ValorReal} on {pagamento.DataEfetivacao} ({pagamento.Autenticacao})");
            }
        }
    }
}
```

`EscreverLinhas` preserves the contents and order of the original records.
To reproduce the bytes, use Latin-1 and the original line endings, including
the presence or absence of a final delimiter. The file reader drops an initial BOM.

## `cnab` CLI

The tool is a dotnet tool (`Cnab.Cli`, command name `cnab`), installed with
`dotnet tool install --global Cnab.Cli`. To run it from source, because it
multi-targets, pass the framework when using `dotnet run`:

```bash
# Validate line lengths, record types, fields and trailer totals:
dotnet run --project src/Cnab.Cli --framework net10.0 -- \
  validate tests/Cnab.Tests/Golden/341_cobranca_400.rem

# Parse a retorno as JSON (or a readable report without --json):
dotnet run --project src/Cnab.Cli --framework net10.0 -- \
  parse tests/Cnab.Tests/Golden/341_cobranca_400.ret --json

# Inspect every field with positions and values:
dotnet run --project src/Cnab.Cli --framework net10.0 -- \
  inspect tests/Cnab.Tests/Golden/341_cobranca_400.rem --bank 341

# Generate a remessa from the sample JSON:
dotnet run --project src/Cnab.Cli --framework net10.0 -- \
  generate examples/titulos.json --bank 237 --layout 400 --output remessa.rem
```

Install the tool built from source (nothing is published):

```bash
dotnet pack src/Cnab.Cli -c Release -o ./.tools
dotnet tool install --tool-path ./.local --add-source ./.tools Cnab.Cli
./.local/cnab --help
```

`generate` accepts `--layout 240|400`, requires `--bank`, writes Latin-1 with
CRLF (or `--lf`) and sends bytes to stdout when `--output` is omitted. With
`--output`, the file is written to a temporary file first and then moved into
place; an existing file is not replaced without `--force` (exit code 1).

The input JSON follows [examples/titulos.json](examples/titulos.json):

- root: `dataGeracao`, `horaGeracao`, `numeroSequencialArquivo`,
  `numeroRemessa`, `convenio` (for BB 400, the 7-digit convênio),
  `codigoBeneficiario`, `codigoProduto`, `carteiraBb` and `variacaoCarteiraBb`;
- `cedente`: name, document, agency, account, DVs and `dadosCooperativa`
  (`cooperativa`, `posto`, `codigoBeneficiario`, `codigoCliente`; Sicredi and
  Sicoob 240 need it for the nosso número check digit);
- `titulos[]`: nosso número, document, species, dates, amount, wallet,
  pagador with address and, optionally, `juros` (`tipo`, `valor`,
  `dataInicio`), `multa` (`tipo`, `valor`, `dataInicio`), `desconto`
  (`valor`, `dataLimite`), `abatimento`, `protesto` (`tipo`, `dias`),
  `sacadorAvalista` (`nome`, `documento`) and `instrucoes`.

Missing or invalid fields exit with code 1; invalid arguments exit with
code 2. No JSON Schema is published yet.

`generate` accepts JSON up to 64 MiB. `validate`, `inspect` and `parse`
accept up to 999,999 records with a maximum of 400 positions each.

## Tests

- **Official vectors** — solved manual examples (per-bank check digits,
  barcode, digitable line and due-date factor).
- **Golden files** — byte-exact remessas and retornos per bank/layout, with
  CRLF preserved by `.gitattributes`.
- **Properties (FsCheck)** — across **all** implemented layouts: exact line
  lengths (240/400), `parse(write(x)) == x` for retornos, and trailer totals
  equal to the sums of the domain models.
- **CLI** — valid and invalid vectors for validate, JSON parsing, inspect and
  byte-exact generation.
- **Cross-check** — `tests/Cnab.CrossCheck.Tests` builds the same title with
  this library and with BoletoNetCore 3.0.1.562 (test project only) and
  compares the fields both implement, for 240 (BB, Santander, Caixa,
  Bradesco, Itaú, Sicredi, Sicoob) and 400 (BB, Bradesco, Itaú, Sicredi).
  Every accepted difference is listed with its reason in
  `Comparador.Excecoes`; expected values in the tests come from the manuals,
  not from BoletoNetCore.
- **Performance** — `DesempenhoLeitorRealTests` reads 999,999 lines of an Itaú
  CNAB 400 retorno with the real reader (`LeitorRetorno400.LerItens`): about
  1.1 s and 2.0 KB allocated per line (net10.0, Release; the 400-character
  line alone is 824 bytes as a .NET string). Before this version,
  `Ler(string)` allocated about 3.3 KB per line. A separate test parses
  1,000,000 CNAB 240 records with the record engine only, not the retorno
  reader. Set `CNAB_VERIFICAR_TEMPO=1` to enforce the 60-second bound on both
  performance tests.
- **Hardening (milestone 5)** — UTF-8 BOM, lone CR, empty/accented paths,
  invalid `--output`, unsupported bank, invalid time, spaces inside numeric
  fields, missing trailer and 1,000 titles; retorno samples cover every
  occurrence family. The executed checklist is at
  [docs/SPEC-CHECKLIST.md](docs/SPEC-CHECKLIST.md).

## Benchmarks

```bash
dotnet run --project benchmarks/Cnab.Benchmarks -c Release
```

Includes `MotorDeRegistros` (1,000 and 100,000 lines), `ParseUmMilhao`, which
measures the record engine on 1,000,000 240-position records, and
`LeitorRetornoReal.LeitorRetorno400_1M`, which measures the real retorno
reader on 999,999 lines (measured: 1.06 s and 1.86 GB allocated in total).

## Roadmap

Not in this version, in priority order (none of this is implemented):

1. CNAB 400 for Santander, Caixa and Sicoob.
2. Check the Sicoob retorno segment T and per-bank payment
   retorno, against their manuals.
3. The banks Banrisul, Safra, Banco do Nordeste, Cresol, Daycoval and
   Unicred/Cecred.
4. A JSON Schema for `cnab generate` input, validated in CI.
5. Boleto rendering (HTML/PDF, Pix QR) — use BoletoNetCore for now.

## License

MIT — [LICENSE](LICENSE). The `Cnab` and `Cnab.Cli` packages are published
to NuGet by the release workflow (`.github/workflows/release.yml`) on every
`v*` tag.
