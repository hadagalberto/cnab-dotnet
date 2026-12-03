# Plano de melhorias 2026-12 — resultado

Plano avaliado em `6804f2d` (nota 5/10). Reavaliação depois das revisões de
juros e de protesto de 2026-12-03: 6,5/10 (antes da revisão de protesto,
6/10). Ver "Nota" no fim. Este relatório diz, item a item, o
que foi feito, o que ficou parcial e por quê, e quais testes provam cada
parte. Regra seguida: um item só é DONE quando todos os critérios de aceite
foram cumpridos com valores esperados tirados de manual oficial (ou, quando o
manual não pôde ser aberto, isso está dito e o item é PARTIAL).

Os valores esperados dos testes vêm dos manuais citados em
[layouts.md](layouts.md). O BoletoNetCore 3.0.1.562 é usado só no projeto de
testes `tests/Cnab.CrossCheck.Tests`, como verificação cruzada.

## Itens

| # | Item | Status | Motivo / observações | Testes |
| --- | --- | --- | --- | --- |
| 1 | CNAB 400: CPF/CNPJ do pagador numérico com zeros | PARTIAL | Itaú (221-234, manual jan/2017) e Inter (223-236 e retorno 227-240, manual V2.2) conferidos no manual. Para Bradesco e Sicredi os manuais não puderam ser baixados: a posição e o preenchimento batem com o BoletoNetCore, mas não com o manual. A condição de emissão do Bradesco (posição 93) passou a 2 pelo mesmo motivo, sem manual. Goldens editados à mão nos bytes afetados. | `Cnab400RemessaTests.PagadorCpf_ZeroPaddedNumeric`, `PagadorCnpj_PermaneceComQuatorzeDigitos`, `Golden400_CpfDoPagadorNumerico`, `Bradesco_CondicaoEmissao_DefaultsTo2`; `VerificacaoCruzadaTests.Remessa400_CamposComunsIguaisABoletoNetCore` |
| 2 | CNAB 400: juros percentual não é gravado como R$/dia | PARTIAL | Itaú (nota 12: valor de mora por dia) e Inter (código 1 valor/dia, 2 taxa mensal em 174-177) conferidos. Bradesco recebe a mesma conversão (mensal ÷ 30) sem o manual. Sicredi: corrigido na revisão de 2026-12-03 (abaixo); todo juro vai como tipo "A" em reais por dia. | `Cnab400RemessaTests.JurosPercentualMensal_ConvertidoParaValorDiario`, `Inter_JurosUsaCodigoDoManual` |
| 3 | BB CNAB 240: bloco do convênio e código da carteira | DONE | "Particularidades BB — Leiaute CNAB 240" (novembro/2026), campos 07.0/11.1 e tabela C006 do BB. Goldens editados à mão. | `Cnab240RemessaTests.BancoDoBrasil_HeaderConvenioNoFormatoBb`, `BancoDoBrasil_SemCarteiraOuVariacao_Rejeitado`, `SegmentoP_CarteiraDesconhecida_Rejeitada`, `BancoDoBrasil_SegmentoP_CodigoDaCarteiraDoManual`, `GoldenBb_ConvenioECarteiraLiteraisDoManual` |
| 4 | Retorno 240: segmento T por banco | PARTIAL | Santander (H7815 v6) e Itaú (jan/2017) com registros próprios e linhas literais do manual. Caixa e Sicoob: os manuais disponíveis não permitiram conferir o T de retorno, então não há par T/U literal (marcados "não verificado" no README). Inter: o manual CNAB 240 do Inter cobre só pagamentos; não há T de cobrança. O helper FEBRABAN deixou de cobrir o Itaú e diz no comentário que só vale para T FEBRABAN. | `Cnab240RetornoSantanderTests.SegmentoT_LayoutSantander_LidoNasPosicoesDoManual`, `SegmentoT_LayoutSantander_MotivosDaPosicao209`, `RetornoSantanderNoLayoutFebraban_ContinuaLidoComSegmentoTFebraban`; `Cnab240RetornoItauTests.SegmentoTU_LayoutItau_LidoNasPosicoesDoManual` |
| 5 | Goldens com oráculo independente | PARTIAL | (b) DONE: projeto `tests/Cnab.CrossCheck.Tests` no CI (ubuntu), um caso por banco suportado pelas duas bibliotecas (240: 001, 033, 104, 237, 341, 748, 756; 400: 001, 237, 341, 748), lista de diferenças aceitas com motivo. A verificação encontrou e corrigiu três defeitos (espécie C015 no segmento P, complementos do P do Itaú, DV do nosso número do Sicredi 400). (a) PARTIAL: há asserções de campo com literais do manual para os goldens BB 240, para o CPF dos quatro goldens 400 e para os campos corrigidos, mas não para todos os campos de todos os goldens. | `VerificacaoCruzadaTests.*`, `Comparador_AcusaCpfSemZerosAEsquerda_Item1`, `Comparador_AcusaConvenioBbECarteiraPeloUltimoDigito_Item3`, `Cnab240RemessaTests.SegmentoP_EspecieDuplicataMercantil_TabelaDoManual`, `Itau_SegmentoP_ComplementosDoManual` |
| 6 | CLI `generate` lê JSON em UTF-8 | DONE | RFC 8259; com e sem BOM; bytes inválidos dão erro de dados. | `CliTests.Generate_JsonUtf8ComAcentos_NormalizaNomes`, `Generate_JsonComBytesInvalidosUtf8_RetornaErroDeDados` |
| 7 | Pacote `Cnab` consumível | DONE | `IsPackable`, metadados, Source Link, `.snupkg`, versão única 0.1.0. O CI empacota, `scripts/verificar-pacote.sh` confere licença, readme, repositório com commit e projectUrl, e `examples/Consumer` compila contra o pacote local. Nada é publicado. | Passos `pack` do CI |
| 8 | Retorno de pagamentos 240 tipado | DONE | `ItemRetorno240.Pagamento` (A, J, O, Z) nas posições FEBRABAN V10.9; ocorrências pela G059 completa (150 códigos), com a tabela do Inter primeiro para 077. Defeito encontrado: as ocorrências de pagamento eram lidas pela C044 de cobrança. | `Cnab240RetornoPagamentoTests.*`, `CliTests.Parse_RetornoPagamento240Json_ExpoePagamentoTipado`, `StreamingTests.Retorno240_LerItens_PagamentoRecebeAutenticacaoDoZ` |
| 9 | Streaming e números de desempenho honestos | PARTIAL | `Ler(TextReader)`, `LerItens(TextReader)`, `Gerar(remessa, TextWriter)`, `CnabEncoding` e benchmark `LeitorRetorno400_1M` feitos. O critério "menos de 1 KB alocado por linha" não foi atingido: a linha de 400 posições já ocupa 824 B como string .NET e é guardada em `LinhaOriginal` para o round-trip. Medido: cerca de 2,0 KB por linha com `LerItens` (antes, 3,3 KB com `Ler(string)`); o teste usa limite de 2.500 B. O README traz os números medidos. | `StreamingTests.*`, `DesempenhoLeitorRealTests.Retorno400_UmMilhaoDeLinhas_ViaTextReader` |
| 10 | Limites de lote e totais | DONE | G038/G056: 99.999 registros por lote e 999.999 por arquivo validados antes de escrever (240 e 400). `CalculadoraDeTotais.QuantidadeRegistros` conta P+Q(+R) com a mesma regra do gerador. A divisão automática de lotes (opcional no plano) não foi feita. | `Cnab240RemessaTests.LoteAcimaDoLimite_MensagemClara`, `LoteNoLimite_GeraSequencial99998`, `Cnab400RemessaTests.RemessaAcimaDoLimiteDeRegistros_MensagemClara`, `CalculadoraDeTotaisTests.QuantidadeRegistros_IgualAoTrailerGerado` (FsCheck) |
| 11 | BB CNAB 400 e matriz de suporte | PARTIAL | Remessa BB 400 convênio 7 DONE pelo manual CBR641 (março/2018), com caso na verificação cruzada (única diferença: espécie, que o BoletoNetCore grava 99 e a nota 07 não tem). O teste pedido como `Cnab400RemessaTests.BancoDoBrasil_Convenio7_CamposDoManual` está em `Cnab400BancoDoBrasilTests`. Retorno BB 400 não implementado: o manual CBR643 não pôde ser lido (em 2026-12-03 a URL do BB respondeu 404 e a cópia no TDN TOTVS, 403), e o plano pede valores literais do manual. Matriz de suporte no README com o teste de cada "sim" em `docs/layouts.md`; Roadmap no README. Os demais bancos e a impressão de boleto ficam no Roadmap. | `Cnab400BancoDoBrasilTests.*` (inclui `BancoDoBrasil_Convenio7_CamposDoManual`, `BancoDoBrasil_DescontoEAbatimento_Notas11E31` e `Itau_EspecieDaNota10`), `VerificacaoCruzadaTests.Remessa400_CamposComunsIguaisABoletoNetCore(BancoDoBrasil400)`, `CliTests.Generate_BancoDoBrasil400_ConvenioEVariacaoDoJson`, `PropriedadesTodosLayoutsTests.Remessa400_TodaLinhaTemExatamente400PosicoesETrailerBate` |
| 12 | CLI `generate`: entrada completa e gravação atômica | PARTIAL | Feitos: juros, multa, desconto, abatimento, protesto, sacador/avalista, instruções, `dadosCooperativa`, carteira/variação BB; gravação em temporário + `File.Move`; sem `--force`, arquivo existente não é substituído (código 1). Não feitos: JSON Schema em `examples/titulos.schema.json` e o passo de CI que valida o exemplo contra ele (exigiria um validador de schema no CI); lotes de pagamento pela CLI. Os testes pedidos pelo plano como `CliTests.Generate_*` estão na classe nova `CliGenerateEntradaTests`. | `CliGenerateEntradaTests.Generate_ComJurosMultaDesconto_EscreveCampos`, `Generate_Sicredi240_ComDadosCooperativa`, `Generate_SacadorEInstrucoes_ChegamAoRegistro`, `Generate_SaidaExistente_SemForce_Falha`, `Generate_SaidaExistente_ComForce_Substitui`, `Generate_DiretorioInexistente_FalhaSemDeixarArquivo` |

## Prova de regressão (item 5)

Com a verificação cruzada rodando contra o código anterior às correções dos
itens 1 e 3, quatro casos falham e apontam exatamente os defeitos:

```
Remessa240_CamposComunsIguaisABoletoNetCore(BancoDoBrasil240)
  BB: convênio, carteira e variação (0 33-52): Cnab "1234567             " x BoletoNetCore "001234567001417019  "
Remessa240_CamposComunsIguaisABoletoNetCore(Caixa240)
  código da carteira (P 58-58): Cnab "4" x BoletoNetCore "1"
Remessa240_CamposComunsIguaisABoletoNetCore(Bradesco240)
  código da carteira (P 58-58): Cnab "9" x BoletoNetCore "1"
Remessa400_CamposComunsIguaisABoletoNetCore(Itau400)
  pagador: tipo e número de inscrição (1 219-234): Cnab "0111144477735   " x BoletoNetCore "0100011144477735"
```

Os testes `Comparador_AcusaCpfSemZerosAEsquerda_Item1` e
`Comparador_AcusaConvenioBbECarteiraPeloUltimoDigito_Item3` reinjetam os dois
defeitos na saída atual e exigem que o comparador os acuse, para que a prova
não dependa de reverter código.

## Defeitos encontrados fora do plano

- Ocorrências de retorno de pagamento interpretadas pela tabela de cobrança
  C044 (item 8).
- Tabela G059 com só 4 códigos (item 8).
- Espécie do Itaú CNAB 400 pela tabela genérica: nota promissória saía 03
  (nota de seguro na nota 10 do Itaú) (item 11).
- Espécie do segmento P: DMI gravado como 01 (cheque na C015) (item 5).
- Citações erradas: manual CNAB 400 do Inter citado como "V9 (06/07/2026)"; o
  PDF na URL citada é a V2.2 de 26/08/2024. Particularidades BB CNAB 240
  citadas como junho/2026 em `docs/layouts.md`; a capa diz novembro/2026.

## Revisão de juros, multa e desconto (2026-12-03)

| Defeito | Correção | Testes |
| --- | --- | --- |
| CNAB 240 P: `PercentualDiario` gravado com o código 2 (taxa mensal) da C018, que não tem código de taxa diária: 0,1% a.d. virava 0,1% a.m. | Código 1 com o valor em reais por dia (título × %) | `JurosMultaDescontoTests.Segmento240P_PercentualDiario_GravadoComoValorPorDia`, `Segmento240P_PercentualMensal_CodigoTaxaMensal`; cruzado: `Remessa240_PercentualDiario_IgualABoletoNetCoreComValorPorDia` |
| Itaú 240 P: percentual gravado cru em 127-141, que é "valor de mora por dia" (2% a.m. virava R$ 2,00/dia); 142 recebia o código do desconto, mas é complemento '0' | Reais por dia; 142 = '0' | `Itau240P_JurosSempreEmReaisPorDia`, `Itau240P_Desconto_Posicao142Zero`; cruzado: `Itau240_PercentualMensal_IgualABoletoNetCoreComValorPorDia` |
| CNAB 240 P sem juros: código '0', fora do domínio C018 | '3' (isento), exceto Itaú ('0', complemento) e Sicoob ('0', não conferido) | `Segmento240P_SemJuros_CodigoIsento`, `Cnab240RemessaTests.GoldenBb_TituloSemJuros_CodigoIsento` (golden `bb_cobranca.rem` editado à mão no byte 118); cruzado: `Remessa240_SemJuros_IgualABoletoNetCore` |
| CNAB 240 R sem multa (emitido por mensagens): código da multa em branco | '0' (BB 14.3R, Itaú nota 31) | `Segmento240R_SemMulta_CodigoZero` |
| Sicredi 400: percentual gravado cru com "B" para taxa diária e mensal (uma das duas 30 vezes errada) | Todo juro como "A" em reais por dia | `Sicredi400_JurosSempreTipoValorEmReaisPorDia` |
| Bradesco 400: multa em valor fixo saía "2" com 0,00% | Rejeitada com mensagem (o layout só tem percentual) | `Bradesco400_MultaEmValor_Rejeitada`, `Bradesco400_MultaPercentual_Gravada` |
| Juros que arredondam para R$ 0,00/dia saíam como "sem juros" | Rejeitados (240 e 400). Com taxa mensal p% só nos campos sem código 2, títulos abaixo de 15 / p reais (1% a.m.: abaixo de R$ 15,00) | `Segmento240P_JurosQueArredondaParaZero_Rejeitado`, `TaxaMensal_TituloPequeno_ArredondaOuRejeitaSoOndeConverte`, `Remessa400_JurosQueArredondaParaZero_Rejeitado` |

Fontes e regras por banco: `docs/layouts.md`, "Juros, multa e desconto". A
prova de regressão foi feita revertendo só o gerador 240: 10 dos 11 casos
cruzados novos falham (por exemplo `juros: código e data (P 118-126): Cnab
"221122026" x BoletoNetCore "121122026"`).

## Revisão de protesto e da data de juros do Santander (2026-12-03)

| Defeito | Correção | Testes |
| --- | --- | --- |
| CNAB 240 P 221: `CancelarInstrucao` saía '2' (C026: protestar dias úteis): um cancelamento pedia protesto | '9' no Santander (nota 25) e no Sicredi (portal 36.3P); CAIXA, Bradesco, Sicoob e BTG: '9' só com movimento 31 (C026), senão rejeitado; BB e Itaú: rejeitado (não têm o código) | `ProtestoTests.Cancelar_Santander_Sicredi_Codigo9`, `Cancelar_Febraban_Movimento31_Codigo9`, `Cancelar_Febraban_OutroMovimento_Rejeitado`, `Cancelar_BB_Itau_Rejeitado`; cruzado: `Protesto240_Cancelamento_IgualABoletoNetCore` (Santander, Sicredi) |
| CNAB 240 P 221: `NegativarDiasCorridos` saía '9' (cancelamento de protesto automático) | '8' (C026, BB, Sicredi); Itaú '7' (nota 18, onde '8' é "não negativar"); Santander rejeitado (nota 25 não tem negativação) | `Negativar_Codigo8EPrazo`, `Itau_Negativar_Codigo7`, `Santander_Negativar_Rejeitado`; cruzado: `Protesto240_NegativacaoBb_IgualABoletoNetCore` |
| CNAB 240 P 221: "não protestar" e título sem protesto saíam '0', fora da C026. No BB, sem código, carteira 31 e 11/17 vinculada são protestadas em 3 dias úteis | `Nenhum`: '3' (Santander '0'). Sem `Protesto`: '3', exceto Itaú ('0' = sem instrução, nota 18) e Santander ('0'). Prazo 222-223 zerado fora de protesto/negativação | `Nenhum_CodigoNaoProtestarEPrazoZerado`, `SemProtesto_CodigoDoDominio`, `Golden240_SemProtesto_ByteDoManual` (sete goldens editados à mão no byte 221); cruzado: `Protesto240_NaoProtestar_IgualABoletoNetCore`, `Protesto240_DiasCorridos_IgualABoletoNetCore` |
| Prazos que o banco lê de outro jeito | BB: protesto em dias corridos só 6-29, 35 ou 40 (37.3P); Sicredi: 3 ou 4 dias são dias úteis (37.3P), então dias corridos com 3/4 são rejeitados | `BB_ProtestarDiasCorridos_PrazosAceitos`, `BB_ProtestarDiasCorridos_PrazoForaDoManual_Rejeitado`, `Sicredi_Prazo3ou4DiasCorridos_Rejeitado` |
| Itaú 400: o prazo ia para 392-393, mas 157-158 ficava em branco; o protesto pedido se perdia | 34 protestar dias corridos, 66 negativação expressa, 10 não protestar (nota 11, obs. A); cancelamento rejeitado (é instrução de alteração: 18, 68, 69) | `Itau400_InstrucaoEPrazo`, `Itau400_SemProtesto_InstrucaoEmBranco`, `Cnab400_TipoSemCodigo_Rejeitado` |
| Bradesco 400: qualquer `Protesto` (inclusive `Nenhum`, negativar e cancelar) saía 06, sem prazo | 06 + dias em 159-160 ou 00/00; negativar e cancelar rejeitados. **Fonte: laravel-boleto**, não o manual (HTTP 403) | `Bradesco400_InstrucaoEPrazo`, `Cnab400_TipoSemCodigo_Rejeitado` |
| Sicredi 400: negativar gravava também o protesto (157-160) | Um ou outro (portal Sicredi 240, 36.3P: "Não é possível protestar e negativar um título ao mesmo tempo"); cancelar rejeitado | `Sicredi400_ProtestoOuNegativacaoNuncaOsDois`; cruzado: `Protesto400_Sicredi_IgualABoletoNetCore` |
| Inter 400: protesto e negativação ignorados sem aviso (o layout V2.2 não tem o campo; 157-159 em branco) | Rejeitados; `Nenhum` aceito | `Cnab400_TipoSemCodigo_Rejeitado`, `Inter400_Nenhum_Aceito` |
| Santander 240, nota 22: data de juros com código 1/2 era `Juros.DataInicio`, mas a nota pede o vencimento; data posterior exige 5/6 | Data gravada = último dia sem juros (`DataInicio` − 1). No vencimento ou antes: 1/2 com o vencimento. Depois: 5 (por 1) ou 6 (por 2) com essa data. Golden `033_cobranca_240.rem` editado à mão (119-126); a asserção antiga com 21122026 para o banco 33 codificava o defeito e foi corrigida com comentário | `JurosMultaDescontoTests.Santander_JurosAteODiaSeguinte_Codigo1ComVencimento`, `Santander_JurosDepoisDoDiaSeguinte_CodigoTolerancia`, `Santander_TaxaMensalAPartirDoDiaSeguinte_Codigo2ComVencimento`, `GoldenSantander_DataJurosIgualAoVencimento` |

Prova de regressão: com o gerador 240 de `f9ce9e8` (antes desta revisão),
10 dos 17 casos cruzados de protesto 240 falham, por exemplo
`Protesto240_Cancelamento_IgualABoletoNetCore(Santander240)`: esperado "900",
obtido "200"; `Protesto240_NaoProtestar_IgualABoletoNetCore(Caixa240)`:
esperado "300", obtido "010". Os 7 de dias corridos passam nas duas versões
(o código '1' não mudou).

Oráculos: os manuais acima (texto citado nos testes) e a BoletoNetCore
3.0.1.562 onde ela não tem o mesmo defeito. Na verificação cruzada da data
de juros do Santander, a BoletoNetCore recebe o vencimento como `DataJuros`
(ela grava a data como recebe); o oráculo da data é a nota 22. O título sem
protesto no Itaú fica fora da verificação cruzada: a BoletoNetCore não tem
"sem instrução".

Status: PARTIAL. Santander, Itaú, BB e Sicredi 240 seguem o manual do banco.
CAIXA, Bradesco, Sicoob e BTG 240 seguem a C026 da FEBRABAN e a BoletoNetCore
(manuais inacessíveis). No 400, Bradesco segue uma implementação de
terceiros e as posições de negativação do Sicredi (193-196) não foram
reconferidas.

## Pendências conhecidas (não corrigidas)

- Protesto em dias úteis ('2' na C026, Santander e Itaú; Sicredi com prazo
  3/4) e "utilizar perfil do beneficiário" (Santander '3') não têm
  `TipoProtesto` próprio e não são gerados.
- Santander nota 22: a nota diz que o juro é cobrado "após" a data; o rótulo
  dos códigos 5/6 na nota 21 diz "cobrar juros a partir de". Vale a nota 22;
  se o banco ler "a partir de", o juro começa um dia antes do pedido.
- Bradesco 400: 06 + dias em 159-160 vem da laravel-boleto, não do manual
  (HTTP 403 em 2026-12-03); prazo mínimo não validado.
- Sicredi 400: negativação em 193-196 ("06" + dias) é da implementação
  anterior; o manual v2.1 deu HTTP 403 e nem a BoletoNetCore nem a
  laravel-boleto gravam negativação nesse layout.
- Itaú 400 sem protesto: 157-160 em branco (a nota 11 não tem código "00").
- Posições Sicoob 38-57 do segmento P não conferidas no manual (exceção
  documentada na verificação cruzada).
- Alguns campos numéricos opcionais são gravados em branco em vez de zeros.
- Manuais CNAB 400 de Bradesco e Sicredi e CNAB 240 de Bradesco, Sicredi e
  BTG não puderam ser abertos nesta revisão; as posições desses bancos são as
  da implementação anterior, conferidas só contra o BoletoNetCore.

## Nota

6,5/10 em 2026-12-03, depois da revisão de protesto (6/10 antes dela, com
um cancelamento de protesto que pedia protesto). Sobe porque os campos de
encargos e protesto do CNAB 240 seguem o manual de cada banco onde ele foi
lido (BB, Santander, Itaú, Sicredi) e nenhum pedido de protesto é mais
descartado ou trocado em silêncio no CNAB 400. Não passa disso porque: os
manuais de CAIXA, Bradesco, Sicoob e BTG (240) e de Bradesco e Sicredi (400)
não puderam ser lidos, e esses bancos seguem a FEBRABAN, a BoletoNetCore ou
uma implementação de terceiros; protesto em dias úteis não é gerado; o
retorno BB 400 e o JSON Schema da CLI não existem; e nem todos os campos dos
goldens têm asserção literal do manual.
