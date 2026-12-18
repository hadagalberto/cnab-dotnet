# Changelog

Todas as mudanças notáveis deste projeto serão documentadas neste arquivo.

O formato segue [Keep a Changelog](https://keepachangelog.com/pt-BR/1.1.0/)
e o projeto adere ao [Versionamento Semântico](https://semver.org/lang/pt-BR/).

## [Unreleased]

## [0.1.0] — 2026-12-18

Primeira versão publicada no NuGet: `Cnab` (biblioteca) e `Cnab.Cli`
(ferramenta `cnab`, `dotnet tool install --global Cnab.Cli`).

### Publicação

- Workflow `release.yml`: a cada tag `v*` igual à `VersionPrefix`, compila,
  testa, gera e confere os pacotes e os publica com Trusted Publishing do
  NuGet (OIDC do GitHub, sem chave de API guardada), pelo ambiente `nuget`,
  que só aceita tags `v*`. Um 409 do nuget.org só passa se a versão existir
  de fato, para que um ID reservado não apareça como "already exists".
- README, CONTRIBUTING e SPEC: o projeto agora publica no NuGet.

### Auditoria independente 2026-12

- Leitura Banco do Brasil CBR643 (convênios de 7 dígitos) e segmento T de
  retorno CAIXA SIGCB, com vetores sintéticos dos manuais oficiais.
- Remessas Pix com chave no segmento B e BR Code nos segmentos J/J-52.
  A remessa de boleto valida os DVs antes de emitir o segmento J.
- Validação de estrutura e totais de remessa, mensagens de erro em campos
  fora da faixa e limites de leitura da CLI. O resumo está em
  [docs/AUDIT-CODEX-2026-12.md](docs/AUDIT-CODEX-2026-12.md).

### Adicionado (plano de melhorias 2026-12)

- Remessa CNAB 400 do Banco do Brasil, convênio de 7 dígitos (manual CBR641,
  março/2018): registros 0, 7, 5 (multa) e 9, com validação de convênio,
  variação, carteira, nosso número, protesto e sacador/avalista pelas notas do
  manual. `Remessa400.ConvenioBb`, `ConvenioLiderBb` e `VariacaoCarteiraBb`.
- Retorno de pagamentos CNAB 240 tipado: `ItemRetorno240.Pagamento` para os
  segmentos A, J, O e Z (valor e data reais, autenticação, ocorrências G059).
- API de streaming: `LeitorRetorno400/240.Ler(TextReader)` e
  `LerItens(TextReader)`, `GeradorRemessa400/240.Gerar(remessa, TextWriter)`
  e `CnabEncoding` (Latin-1, BOM UTF-8 descartado).
- Pacote `Cnab` empacotável (metadados, Source Link, `.snupkg`), versão única
  0.1.0; o CI empacota, confere os pacotes e compila `examples/Consumer`. Nada
  é publicado.
- Projeto de testes `tests/Cnab.CrossCheck.Tests`: verificação cruzada com o
  BoletoNetCore 3.0.1.562 em 240 e 400.
- CLI `generate`: juros, multa, desconto, abatimento, protesto,
  sacador/avalista, instruções, `dadosCooperativa`, `carteiraBb` e
  `variacaoCarteiraBb`; gravação atômica de `--output` e opção `--force`;
  `inspect` reconhece a remessa BB 400.
- README: matriz de suporte por banco e layout, com o teste de cada célula em
  `docs/layouts.md`, e seção Roadmap.

### Corrigido (plano de melhorias 2026-12)

- CNAB 400: CPF/CNPJ do pagador numérico com zeros à esquerda (Itaú, Bradesco,
  Sicredi, Inter); juros percentuais convertidos em valor diário (Itaú,
  Bradesco) e códigos próprios do Inter; Bradesco condição de emissão 2.
- CNAB 400 Itaú: espécie pela nota 10 do manual (nota promissória saía 03,
  nota de seguro). Sicredi 400: DV do nosso número calculado, não zero à
  esquerda.
- CNAB 240 BB: bloco do convênio nos headers no formato do BB e código da
  carteira no segmento P por tabela do banco, não pelo último dígito.
- CNAB 240: espécie do segmento P pela tabela C015 (DMI = 03) ou do banco;
  complementos do segmento P do Itaú.
- Retorno 240: segmento T próprio do Santander (H7815) e do Itaú.
- Retorno de pagamentos 240: ocorrências pela G059 completa, não pela C044
  de cobrança ("02" é cancelamento, não entrada confirmada).
- Limites de registros por lote (99.999) e por arquivo (999.999) validados
  antes de escrever; `CalculadoraDeTotais.QuantidadeRegistros` igual ao
  trailer do lote.
- CLI `generate` lê o JSON como UTF-8.
- Citações: manual CNAB 400 do Inter é a V2.2 (26/08/2024), não "V9"; as
  Particularidades BB CNAB 240 citadas são de novembro/2026.

- Juros, multa e desconto (revisão 2026-12-03): no CNAB 240, juros em
  percentual ao dia saíam com o código 2 (taxa mensal) da C018 e agora saem
  com o código 1 e o valor em reais por dia; no Itaú 240 todo percentual era
  gravado como reais e agora vira reais por dia, e a posição 142 é '0';
  título sem juros usa o código 3 (isento); segmento R sem multa grava '0'.
  No CNAB 400, o Sicredi grava todo juro como valor por dia (tipo "A") e o
  Bradesco rejeita multa em valor fixo, que saía como 0%. Juros que
  arredondam para R$ 0,00 por dia são rejeitados: onde a taxa mensal p% vira
  reais por dia (Itaú 240; Itaú, Bradesco, BB e Sicredi 400), títulos abaixo
  de 15 / p reais (R$ 15,00 a 1% a.m.).
- Protesto (revisão 2026-12-03), CNAB 240 segmento P, posição 221:
  `TipoProtesto.CancelarInstrucao` saía '2' (protestar em dias úteis), ou
  seja, um cancelamento pedia protesto. Agora sai '9' no Santander e no
  Sicredi; nos bancos que seguem a FEBRABAN (CAIXA, Bradesco, Sicoob, BTG),
  '9' só com o movimento 31, como a C026 exige; BB e Itaú rejeitam (não têm
  o código). `NegativarDiasCorridos` saía '9' (cancelamento) e agora sai '8'
  (Itaú: '7'; Santander rejeita). "Não protestar" saía '0', fora do
  domínio, e agora sai '3' (Santander '0'). **Mudança de comportamento:**
  título sem `Protesto` passa de '0' a '3' (exceto Itaú, que mantém '0' =
  sem instrução, e Santander). No BB isso importa: sem código, carteira 31 e
  11/17 vinculada são protestadas em 3 dias úteis (Particularidades 36.3P).
  O prazo 222-223 só é gravado para protesto e negativação; BB rejeita prazo
  de protesto fora de 6-29, 35 e 40 dias; Sicredi rejeita 3 ou 4 dias
  corridos (lidos como dias úteis).
- Protesto no CNAB 400: Itaú gravava o prazo mas deixava a instrução em
  branco (o pedido se perdia) e agora grava 34, 66 ou 10 (nota 11); Bradesco
  gravava 06 para qualquer protesto, sem prazo, e agora grava 06 + dias ou
  00 (fonte: laravel-boleto; manual inacessível) e rejeita negativação e
  cancelamento; Sicredi gravava protesto também ao negativar e agora grava um
  ou outro; Inter, que não tem campo de protesto, rejeita o pedido em vez de
  ignorá-lo. Cancelamento é rejeitado em todos os layouts 400.
- Santander 240, nota 22 do H7815: a data de juros com os códigos 1/2 passa a
  ser o vencimento; juros que começam depois do dia seguinte ao vencimento
  usam os códigos de tolerância 5/6 com a data do último dia sem juros.

Detalhes, pendências e testes por item: `docs/IMPROVEMENTS-2026-12.md`.

### Corrigido (re-verificação independente 2026-11-20)

- Arrecadação: DVs dos blocos da linha de 48 dígitos passam a usar módulo 10
  (identificador 6/7) ou módulo 11 (8/9), como o DV geral; `LerValor` converte
  os 11 dígitos de centavos em reais; segmento O confere o valor efetivo do
  código de barras com `Pagamento.Valor`.
- Sicredi/Sicoob: dados da cooperativa do cedente são passados ao gerador,
  que calcula ou verifica o DV do nosso número; DV errado é rejeitado.
- Retorno 240/400: `LinhaOriginal` preserva a linha lida byte a byte (nome com
  caixa original e campos numéricos em branco). Fixtures e goldens 400
  restaurados para saída realista de banco; código da empresa do Bradesco no
  retorno passa a X(20) para aceitar alinhamento à esquerda com brancos.
- Golden `001_cobranca_240.ret`: segmentos T/U reconstruídos campo a campo
  conforme FEBRABAN V10.9, com valores realistas; teste afirma todas as posições.
- Itaú 400: código de liquidação (393-394) passa a alfanumérico (`AA`, `BC`).
- Bradesco 400: código da empresa com caracteres não numéricos é rejeitado.
  Detalhes em `docs/REVIEW-FIXES.md`.

### Corrigido (revisão independente 2026-11-20)

- G057 no trailer de lote de cobrança 240 (posições 18-23) e comentário
  incorreto sobre sua inexistência.
- Inversão do fator de vencimento: desempate dos dois ciclos por data de
  referência (padrão: hoje); segmento J 92-99 passa a usar o ciclo recente.
- Fator acima de 9999 (vencimento após 13/10/2049) agora é rejeitado.
- Arrecadação (prefixo 8): linha digitável de 48 posições, DVs módulo 10/11,
  segmento O e valor de 11 posições; boleto com prefixo 8 é rejeitado.
- Lotes de pagamento com formas de lançamento misturadas são rejeitados.
- Campos documentados como "Zeros" nos layouts Itaú/Bradesco/Sicredi/Inter 400
  passam a ser gravados com zeros (causa raiz: `ConteudoFiller` do atributo).
- Código da empresa do Bradesco 400 é numérico 9(20), zero-padded.
- Nosso número do segmento P: convênio + DV (BB) e DV (Santander); validação
  para BTG, Sicredi e Sicoob.
- Modalidade SIGCB da CAIXA no segmento P passa de `00` fixo para `14`
  (registrado/emissão beneficiário), configurável nas opções.
- Retorno 400/240 resserializa registros tipados; golden 240 `.ret` escrito à
  mão e adicionado. Detalhes em `docs/REVIEW-FIXES.md`.

### Adicionado (marco 1)

- Scaffold da solução: biblioteca `Cnab` multi-alvo (`net8.0;net10.0`),
  testes (`xUnit` + `FsCheck` + `Verify`), benchmarks (`BenchmarkDotNet`),
  CI GitHub Actions (ubuntu/windows/macos, .NET 8 + 10), `LICENSE` (MIT),
  `.gitattributes` (LF), `.editorconfig` e warnings como erros.
- Motor de registros de largura fixa com campos declarativos e
  leitores/escritores compilados (sem reflexão por registro), validação de
  comprimento 240/400 e erros com linha/coluna/campo
  (`Cnab.Arquivo`).
- Normalização de texto para o charset CNAB (`Cnab.Texto.CharsetCnab`).
- Fator de vencimento com a regra do reinício de 22/02/2025, código de
  barras (44 posições) e linha digitável (47 dígitos) com composição,
  reversão e validação de DVs (`Cnab.Boleto`).
- Algoritmos por banco com vetores oficiais: BB (Anexo XI do Doc5175: módulo 11
  com pesos 9 a 2 da direita para a esquerda, resto 10 → "X", vetor
  05009401448 → 1; campos livres dos anexos VII/IX), Bradesco (módulo 11 base 7
  com dígito "P"), Itaú (DAC módulo 10 com variantes por carteira), Santander
  (módulo 11 com regra de resto 0/1/10), Caixa SIGCB (DV do nosso número, do
  código do beneficiário, do campo livre, da conta e de agência/conta), Inter
  (DV do NN = módulo 10 sobre agência+carteira+NN, vetor 0001/110/0004309540
  → 1; campo livre da seção 7.1.3), Sicredi (DV sobre
  cooperativa/posto/beneficiário), Sicoob (constante "3197") e BTG (campo livre
  publicado no portal do desenvolvedor) (`Cnab.Bancos`).
- Correção do motor: campos `int` não anuláveis agora usam o leitor com
  verificação de faixa, gerando `CampoCnabException` com linha/coluna/campo em
  vez de `OverflowException`.
- Fontes oficiais buscadas e citadas (FEBRABAN FB-009/2023 via Banpara Anexos
  02/03, manuais Doc5175/BB, CNAB400/Inter e portal BTG) em
  `docs/layouts.md`.
- Domínio: cedente, pagador, sacador avalista, conta bancária, título (juros,
  multa, desconto, protesto, instruções), pagamento (TED/DOC/Pix/boleto/
  tributo) e lotes com totais de trailer calculados (`Cnab.Modelo`).
- Registro das fontes oficiais (nome, versão, URL, regras capturadas e
  pendências) em `docs/layouts.md`.

### Adicionado (marco 3)

- Remessa e retorno CNAB 240 para Bradesco (237), Itaú (341), Sicredi (748) e
  BTG (208), com perfis em `PerfilBanco240` e ajustes dinâmicos documentados
  em `AjustesBanco240` (DAC do Itaú, decomposição do nosso número do
  Bradesco, agência sem DV do Sicredi e valores fixos do BTG).
- Remessa de pagamentos CNAB 240 do Inter (077) com versão 107/046 e agência
  única 00001/DV 9; tabela própria de ocorrências de retorno (231-240).
- Motor CNAB 400 (`Cnab.Layouts.Cnab400`): registros declarativos de 400
  posições, gerador de remessa, leitor de retorno, modelos tipados e tabelas
  de ocorrências/motivos por banco.
- Remessa e retorno CNAB 400 para Itaú, Bradesco, Sicredi e Inter, incluindo
  valores, tarifas, datas de ocorrência/crédito e tabelas completas de
  ocorrências e motivos extraídas dos manuais oficiais.
- Round-trip byte-exato de retornos 240/400 preservando as linhas originais
  dos cabeçalhos, detalhes e trailers.
- Golden files por banco/layout em `tests/Cnab.Tests/Golden/` e testes
  `GoldenFilesMilestone3Tests` comparando byte a byte gerador/leitor.
- Registro integral das fontes do marco 3 (manuais I1/I2, B3/B4/B1', S3/S4,
  IN1/IN2, T1/T2 e F4) com versões, URLs, posições e desvios em
  `docs/layouts.md`.

### Adicionado (marco 5)

- `docs/SPEC-CHECKLIST.md`: verificação linha a linha do SPEC com status,
  comando/teste executado e evidência para cada requisito.
- Golden files byte-exatos de cobrança 240 para BB (001), Santander (033),
  Caixa (104) e Sicoob (756), fechando a cobertura dos oito bancos com layout
  de cobrança 240.
- Amostras de retorno 240 e 400 para **todas** as famílias de ocorrência
  (`OcorrenciasFamiliaTests`), respeitando os de-para próprios do Itaú 400.
- `HostileInputTests`: BOM UTF-8, CR solto, caminhos vazios e com
  espaços/acentos, diretório de saída inexistente, banco não suportado,
  `horaGeracao` inválida, campo numérico com espaço no meio, trailer ausente,
  retorno corrompido, 1.000 títulos e saída `--lf`/stdout.
- Correções de robustez: separação unificada de linhas (`LinhasCnab`), leitura
  de arquivo sem exceções não capturadas, validação de `--bank`, de hora e de
  trailer, e rejeição de espaços em campos numéricos preenchidos.
- Exemplos de biblioteca dos READMEs agora são compilados e executados por
  `ReadmeExamplesTests`.

### Adicionado (marco 4)

- Ferramenta `dotnet cnab` (`src/Cnab.Cli`, comando `cnab`, pacote local
  `Cnab.Cli`) com os quatro comandos do SPEC: `validate` (comprimento, tipo de
  registro, campos e totais de trailer, com linha/coluna/campo), `parse`
  (resumo ou JSON de ocorrências, motivos e valores), `inspect` (tabela
  campo a campo com posições e valores) e `generate` (remessa 240/400 a
  partir de JSON, saída Latin-1/CRLF com opção `--lf`).
- `Cnab.Arquivo.MetadadosRegistro`: metadados declarativos cacheados
  (comprimento, campos e valores) usados pela inspeção sem duplicar regras de
  layout.
- Testes da CLI (`CliTests`) com vetores válidos e inválidos para os quatro
  comandos, incluindo erros de uso (código 2) e de dados (código 1).
- Testes de propriedade FsCheck (`PropriedadesTodosLayoutsTests`) cobrindo
  **todos** os layouts: comprimento exato das linhas, `parse(write(x)) == x`
  nos retornos 240/400 e totais de trailer iguais às somas dos modelos.
- Benchmark `ParseUmMilhao` (BenchmarkDotNet) e teste
  `DesempenhoParseUmMilhaoTests`: 1.000.000 de linhas CNAB 240 com limite
  generoso de 60 s e soma de verificação.
- `examples/titulos.json` e READMEs (pt-BR/en) com exemplos executáveis da
  biblioteca e da CLI; `docs/layouts.md` com a matriz de cobertura por banco,
  as regras de leitura da CLI e o registro do marco 4; `CONTRIBUTING.md`
  atualizado.
