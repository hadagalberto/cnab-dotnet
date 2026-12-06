namespace Cnab.Cli;

using Cnab.Arquivo;
using Cnab.Layouts.Cnab240.Registros;
using Cnab.Layouts.Cnab400.Registros;
using Cnab.Modelo;

/// <summary>Implementação de <c>cnab validate</c>.</summary>
public static class ComandoValidate
{
    /// <summary>Valida comprimento, tipo e campos de todas as linhas do arquivo.</summary>
    /// <param name="opcoes">Opções já interpretadas.</param>
    /// <returns>Relatório de validação.</returns>
    public static ResultadoCli Executar(Cli.Opcoes opcoes)
    {
        try
        {
            using var leitor = new LeitorCnab(opcoes.Alvo);
            var linhas = leitor.LerLinhas();
            var layout = ArquivoCnab.DetectarLayout(linhas);
            var banco = ResolverBanco(linhas[0], layout, opcoes.Banco);
            var ehRemessa = ArquivoCnab.EhRemessa(linhas[0], layout);
            var erros = new ErrosValidacao();
            var avisos = new List<string>();
            var inicioLote = -1;
            var pagamento = false;
            decimal soma = 0;

            var colunaTipo = layout == LayoutArquivo.Cnab240 ? 8 : 1;
            var colunaSentido = layout == LayoutArquivo.Cnab240 ? 143 : 2;
            if (linhas[0][colunaTipo - 1] != '0' || linhas[0][colunaSentido - 1] is not ('1' or '2'))
            {
                erros.Add($"linha 1: esperado header (posição {colunaTipo}) com código de remessa/retorno 1 ou 2 (posição {colunaSentido}).");
            }

            for (var i = 0; i < linhas.Count; i++)
            {
                var numeroLinha = i + 1;
                var linha = linhas[i];
                if (linha.Length != (int)layout)
                {
                    erros.Add(
                        $"linha {numeroLinha}: comprimento {linha.Length}, esperado {(int)layout} "
                        + $"(TamanhoRegistroException)");
                    continue;
                }

                var tipo = linha[colunaTipo - 1];
                if ((tipo == '0' && i != 0) || (tipo == '9' && i != linhas.Count - 1))
                {
                    erros.Add($"linha {numeroLinha}: header ou trailer de arquivo fora de posição.");
                }

                if (layout == LayoutArquivo.Cnab240 && tipo == '1')
                {
                    if (inicioLote >= 0)
                    {
                        erros.Add($"linha {numeroLinha}: lote anterior sem trailer de lote.");
                    }

                    inicioLote = i;
                    pagamento = linha[8] == 'C';
                    soma = 0;
                }

                var tipoRegistro = ArquivoCnab.ObterTipoNoArquivo(layout, linha, banco, ehRemessa, linhas[0], pagamento);
                if (tipoRegistro is null)
                {
                    erros.Add($"linha {numeroLinha}: tipo de registro não reconhecido (posição {colunaTipo}).");
                    continue;
                }

                try
                {
                    var registro = ArquivoCnab.LerRegistro(tipoRegistro, linha, numeroLinha);
                    if (layout == LayoutArquivo.Cnab240 && tipo == '5')
                    {
                        var quantidade = registro is TrailerLotePagamento240 trailerPagamento
                            ? trailerPagamento.QuantidadeRegistros
                            : ((TrailerLoteCobranca240)registro).QuantidadeRegistros;
                        if (inicioLote < 0 || (ehRemessa && quantidade != i - inicioLote + 1))
                        {
                            erros.Add($"linha {numeroLinha}: trailer de lote ausente de contexto ou com quantidade de registros incorreta (posições 18-23).");
                        }

                        if (ehRemessa && registro is TrailerLotePagamento240 trailer && trailer.SomatoriaValores != soma)
                        {
                            erros.Add($"linha {numeroLinha}: trailer de lote de pagamento informa {trailer.SomatoriaValores}, somatória calculada {soma} (posições 24-41).");
                        }

                        inicioLote = -1;
                        pagamento = false;
                    }
                    else if (layout == LayoutArquivo.Cnab240 && tipo == '3' && inicioLote < 0)
                    {
                        erros.Add($"linha {numeroLinha}: detalhe fora de lote.");
                    }
                    else if (ehRemessa && pagamento)
                    {
                        soma += registro switch
                        {
                            SegmentoA240 a => a.ValorPagamento,
                            SegmentoJ240 j => j.ValorPagamento,
                            SegmentoO240 o => o.ValorPagamento,
                            _ => 0m,
                        };
                    }
                }
                catch (Exception ex) when (ex is CampoCnabException or TamanhoRegistroException or ArgumentException)
                {
                    erros.Add($"linha {numeroLinha}: {ex.Message}");
                }
            }

            if (inicioLote >= 0)
            {
                erros.Add($"linha {inicioLote + 1}: lote sem trailer de lote.");
            }

            ValidarTrailers(linhas, layout, banco, ehRemessa, erros, avisos);

            if (erros.Count > 0)
            {
                return ResultadoCli.Erro(
                    $"{erros.Count} erro(s) em {linhas.Count} registro(s) CNAB {(int)layout}:\n"
                    + erros.Detalhes());
            }

            var cabecalho = new List<string>
            {
                $"OK: {linhas.Count} registro(s) CNAB {(int)layout} validado(s)"
                    + (banco is null ? "." : $" (banco {banco.Codigo:000} - {banco.Nome})."),
            };
            cabecalho.AddRange(avisos.Select(a => "AVISO: " + a));
            return ResultadoCli.Ok(string.Join(Environment.NewLine, cabecalho) + Environment.NewLine);
        }
        catch (Exception ex) when (ex is not ArgumentException && ArquivoTexto.EhFalhaDeArquivo(ex))
        {
            return ResultadoCli.Erro($"Não foi possível ler '{opcoes.Alvo}': {ex.Message}");
        }
        catch (Exception ex) when (ex is CliException or CampoCnabException or TamanhoRegistroException or ArgumentException
                                       or FormatException or InvalidOperationException)
        {
            return ResultadoCli.Erro(ex.Message);
        }
    }

    private static Banco? ResolverBanco(string primeiraLinha, LayoutArquivo layout, int? informado)
    {
        var detectado = ArquivoCnab.DetectarBanco(primeiraLinha, layout);
        if (informado is not null)
        {
            var banco = Bancos.Obter(informado.Value);
            if (detectado is not null && detectado.Codigo != banco.Codigo)
            {
                throw new CliException(
                    $"Banco do header ({detectado.Codigo:000}) difere do informado ({banco.Codigo:000}).");
            }

            return banco;
        }

        return detectado;
    }

    private static void ValidarTrailers(
        IReadOnlyList<string> linhas,
        LayoutArquivo layout,
        Banco? banco,
        bool ehRemessa,
        ErrosValidacao erros,
        List<string> avisos)
    {
        var ultima = linhas[^1];
        var tipoUltima = ArquivoCnab.ObterTipoRegistro(layout, ultima, banco, ehRemessa);
        var ehTrailerArquivo = layout == LayoutArquivo.Cnab240
            ? tipoUltima == typeof(TrailerArquivo240)
            : tipoUltima is not null && tipoUltima.Name.StartsWith("Trailer", StringComparison.Ordinal);
        if (!ehTrailerArquivo)
        {
            // Um remessa sem trailer de arquivo está incompleta mesmo que todas
            // as linhas presentes tenham comprimento e campos válidos.
            if (ehRemessa && (layout == LayoutArquivo.Cnab240 || banco is not null))
            {
                erros.Add("trailer de arquivo ausente: a última linha não é um trailer de arquivo.");
            }

            return;
        }

        if (layout == LayoutArquivo.Cnab240)
        {
            var trailer = RegistroCnab<TrailerArquivo240>.Ler(ultima, linhas.Count);
            var quantidadeLotes = linhas.Count(l => l.Length > 7 && l[7] == '1');
            if (trailer.QuantidadeRegistros != linhas.Count)
            {
                var mensagem = $"trailer de arquivo informa {trailer.QuantidadeRegistros} registros, "
                    + $"arquivo tem {linhas.Count}.";
                if (ehRemessa)
                {
                    erros.Add(mensagem);
                }
                else
                {
                    avisos.Add(mensagem);
                }
            }

            if (trailer.QuantidadeLotes != quantidadeLotes)
            {
                var mensagem = $"trailer de arquivo informa {trailer.QuantidadeLotes} lotes, encontrados {quantidadeLotes}.";
                if (ehRemessa)
                {
                    erros.Add(mensagem);
                }
                else
                {
                    avisos.Add(mensagem);
                }
            }

            return;
        }

        if (banco is null || !ehRemessa)
        {
            return;
        }

        var sequencial = banco.Codigo switch
        {
            1 => RegistroCnab<TrailerRemessaBancoDoBrasil400>.Ler(ultima, linhas.Count).NumeroSequencial,
            341 => RegistroCnab<TrailerRemessaItau400>.Ler(ultima, linhas.Count).NumeroSequencial,
            237 => RegistroCnab<TrailerRemessaBradesco400>.Ler(ultima, linhas.Count).NumeroSequencial,
            748 => RegistroCnab<TrailerRemessaSicredi400>.Ler(ultima, linhas.Count).NumeroSequencial,
            77 => ValidarTrailerInter400(linhas, erros),
            _ => linhas.Count,
        };
        if (sequencial != linhas.Count)
        {
            erros.Add($"trailer de arquivo informa sequencial {sequencial}, arquivo tem {linhas.Count} registros.");
        }
    }

    private static int ValidarTrailerInter400(IReadOnlyList<string> linhas, ErrosValidacao erros)
    {
        // Inter CNAB 400 V2.2, §4.5: o campo 2–7 não conta os registros opcionais de e-mail.
        var trailer = RegistroCnab<TrailerRemessaInter400>.Ler(linhas[^1], linhas.Count);
        var quantidadeBoletos = linhas.Count(linha => linha.Length == 400 && linha[0] == '1');
        if (trailer.QuantidadeBoletos != quantidadeBoletos)
        {
            erros.Add($"trailer de arquivo informa {trailer.QuantidadeBoletos} boletos (posições 2-7), encontrados {quantidadeBoletos}.");
        }

        return trailer.NumeroSequencial;
    }

    private sealed class ErrosValidacao
    {
        private const int Limite = 20;
        private readonly List<string> _detalhes = new(Limite);

        public int Count { get; private set; }

        public void Add(string erro)
        {
            Count++;
            if (_detalhes.Count < Limite)
            {
                _detalhes.Add("  - " + erro);
            }
        }

        public string Detalhes() => string.Join("\n", _detalhes)
            + (Count > Limite ? $"\n  ... e mais {Count - Limite} erro(s)." : string.Empty);
    }
}
