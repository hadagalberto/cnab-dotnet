namespace Cnab.Layouts.Cnab400;

using System.Globalization;
using Cnab.Arquivo;
using Cnab.Layouts.Cnab240;
using Cnab.Layouts.Cnab400.Registros;
using Cnab.Modelo;

/// <summary>
/// Leitura de arquivos retorno CNAB 400 de cobrança. Os registros de detalhe
/// são tipados por banco e produzem <see cref="ItemRetorno400"/> com ocorrência,
/// motivos, valores e datas publicados no manual correspondente. As linhas
/// originais são preservadas para round-trip byte-exato.
/// </summary>
public static class LeitorRetorno400
{
    /// <summary>Parseia um arquivo retorno CNAB 400.</summary>
    /// <param name="conteudo">Conteúdo textual do arquivo (CRLF ou LF).</param>
    /// <param name="banco">Banco esperado; quando informado, confere o cabeçalho.</param>
    /// <returns>Arquivo parseado.</returns>
    public static Retorno400 Ler(string conteudo, Banco? banco = null)
    {
        ArgumentNullException.ThrowIfNull(conteudo);
        return LerLinhas(LinhasCnab.Separar(conteudo), banco);
    }

    /// <summary>
    /// Parseia um arquivo retorno CNAB 400 lido de um <see cref="TextReader"/>
    /// (CRLF, LF ou CR), sem montar o arquivo inteiro numa string. Para
    /// arquivos em disco use <see cref="CnabEncoding.AbrirLeitor(string)"/>,
    /// que lê em Latin-1. Para não manter todos os itens em memória, use
    /// <see cref="LerItens(TextReader, Banco?)"/>.
    /// </summary>
    /// <param name="leitor">Leitor do arquivo; não é fechado.</param>
    /// <param name="banco">Banco esperado; quando informado, confere o cabeçalho.</param>
    /// <returns>Arquivo parseado.</returns>
    public static Retorno400 Ler(TextReader leitor, Banco? banco = null)
    {
        ArgumentNullException.ThrowIfNull(leitor);
        var linhas = new List<string>();
        while (leitor.ReadLine() is { } linha)
        {
            linhas.Add(linha);
        }

        return LerLinhas(linhas, banco);
    }

    /// <summary>
    /// Lê os itens (detalhes) um a um, sem guardar as linhas já lidas: cada
    /// item é devolvido assim que a linha seguinte confirma que ele não é o
    /// trailer. Valida o header antes do primeiro item e o trailer depois do
    /// último, com as mesmas regras de <see cref="Ler(string, Banco?)"/>; um
    /// erro aparece quando a linha com problema é alcançada, depois dos itens
    /// anteriores já terem sido devolvidos.
    /// </summary>
    /// <param name="leitor">Leitor do arquivo; não é fechado.</param>
    /// <param name="banco">Banco esperado; quando informado, confere o cabeçalho.</param>
    /// <returns>Itens na ordem do arquivo.</returns>
    public static IEnumerable<ItemRetorno400> LerItens(TextReader leitor, Banco? banco = null)
    {
        ArgumentNullException.ThrowIfNull(leitor);
        return Iterar(leitor, banco);
    }

    private static IEnumerable<ItemRetorno400> Iterar(TextReader leitor, Banco? banco)
    {
        var primeira = leitor.ReadLine();
        var segunda = primeira is null ? null : leitor.ReadLine();
        var terceira = segunda is null ? null : leitor.ReadLine();
        if (terceira is null)
        {
            throw new CampoCnabException("Arquivo retorno CNAB 400 incompleto: esperado header, detalhe e trailer.");
        }

        ValidarTamanho(primeira!, 1);
        var emissor = banco ?? DetectarBanco(primeira!);
        _ = LerCabecalho(primeira!, emissor);

        // "anterior" só vira item quando há uma linha depois dela: a última
        // linha do arquivo é o trailer.
        var anterior = segunda!;
        var numeroAnterior = 2;
        var atual = terceira;
        while (atual is not null)
        {
            ValidarTamanho(anterior, numeroAnterior);
            var tipo = TipoRegistro(anterior, numeroAnterior);
            yield return LerRegistroIntermediario(anterior, emissor, tipo, numeroAnterior);

            anterior = atual;
            numeroAnterior++;
            atual = leitor.ReadLine();
        }

        ValidarTamanho(anterior, numeroAnterior);
        _ = LerTrailer(anterior, emissor, numeroAnterior);
    }

    private static Retorno400 LerLinhas(IReadOnlyList<string> linhas, Banco? banco)
    {
        if (linhas.Count < 3)
        {
            throw new CampoCnabException("Arquivo retorno CNAB 400 incompleto: esperado header, detalhe e trailer.");
        }

        ValidarTamanhos(linhas);
        var emissor = banco ?? DetectarBanco(linhas[0]);
        var cabecalho = LerCabecalho(linhas[0], emissor);
        var itens = new List<ItemRetorno400>();
        for (var i = 1; i < linhas.Count - 1; i++)
        {
            var linha = linhas[i];
            var tipo = TipoRegistro(linha, i + 1);
            itens.Add(LerRegistroIntermediario(linha, emissor, tipo, i + 1));
        }

        var trailer = LerTrailer(linhas[^1], emissor, linhas.Count);
        return new Retorno400
        {
            Banco = emissor,
            HeaderArquivo = cabecalho,
            Itens = itens,
            TrailerArquivo = trailer,
        };
    }

    /// <summary>
    /// Devolve as linhas exatamente como lidas. A reescrita dos registros
    /// tipados normalizaria nomes para maiúsculas e preencheria com zeros os
    /// campos numéricos em branco que os bancos realmente enviam, escondendo
    /// o conteúdo do arquivo e criando um round-trip circular.
    /// </summary>
    /// <param name="retorno">Retorno parseado.</param>
    /// <returns>Linhas sem delimitadores, byte-idênticas às linhas lidas.</returns>
    public static IReadOnlyList<string> EscreverLinhas(Retorno400 retorno)
    {
        ArgumentNullException.ThrowIfNull(retorno);
        var linhas = new List<string> { retorno.HeaderArquivo.LinhaOriginal };
        foreach (var item in retorno.Itens)
        {
            linhas.Add(item.LinhaOriginal);
        }

        linhas.Add(retorno.TrailerArquivo.LinhaOriginal);
        return linhas;
    }

    private static void ValidarTamanhos(IReadOnlyList<string> linhas)
    {
        for (var i = 0; i < linhas.Count; i++)
        {
            ValidarTamanho(linhas[i], i + 1);
        }
    }

    private static void ValidarTamanho(string linha, int numeroLinha)
    {
        if (linha.Length != Codigos400.TamanhoRegistro)
        {
            throw new TamanhoRegistroException(
                "Linha de retorno CNAB 400 com tamanho incorreto",
                Codigos400.TamanhoRegistro,
                linha.Length,
                numeroLinha);
        }
    }

    private static Banco DetectarBanco(string linha)
    {
        // Os quatro layouts implementados gravam o código do banco nas
        // posições 77-79 do header (Itaú, Bradesco, Sicredi e Inter).
        var codigo = linha.Substring(76, 3);
        if (int.TryParse(codigo, NumberStyles.None, CultureInfo.InvariantCulture, out var numero))
        {
            if (Bancos.TentarObter(numero, out var banco))
            {
                return banco!;
            }
        }

        throw new CampoCnabException(
            "Não foi possível identificar o banco pelo header; informe o banco esperado no parâmetro 'banco'.");
    }

    private static int TipoRegistro(string linha, int numeroLinha)
    {
        var texto = linha[..1];
        return int.TryParse(texto, NumberStyles.None, CultureInfo.InvariantCulture, out var tipo)
            ? tipo
            : throw new CampoCnabException(
                "Tipo de registro não numérico", "Tipo de Registro", numeroLinha, 1, 1);
    }

    private static CabecalhoRetorno400 LerCabecalho(string linha, Banco banco)
    {
        if (linha[0] != '0')
        {
            throw new CampoCnabException("Primeira linha não é header de arquivo (tipo 0).", "Tipo de Registro", 1, 1, 1);
        }

        if (linha[1] != '2')
        {
            throw new CampoCnabException("Esperado código 2 de retorno.", "Código Remessa/Retorno", 1, 2, 1);
        }

        if (!linha.AsSpan(76, 3).SequenceEqual(banco.Codigo.ToString("000", CultureInfo.InvariantCulture)))
        {
            throw new CampoCnabException($"Banco do header difere do esperado ({banco.Codigo:000}).", "Código do Banco", 1, 77, 3);
        }

        return banco.Codigo switch
        {
            341 => CabecalhoItau(RegistroCnab<HeaderRetornoItau400>.Ler(linha, 1), linha),
            237 => CabecalhoBradesco(RegistroCnab<HeaderRetornoBradesco400>.Ler(linha, 1), linha),
            748 => CabecalhoSicredi(RegistroCnab<HeaderRetornoSicredi400>.Ler(linha, 1), linha),
            77 => RegistrosInter400.LerCabecalho(linha),
            1 => RetornoBancoDoBrasil400.LerCabecalho(linha),
            _ => throw new ArgumentException($"Banco {banco} sem leitor de retorno CNAB 400.", nameof(banco)),
        };
    }

    private static CabecalhoRetorno400 CabecalhoItau(HeaderRetornoItau400 h, string linha) => new()
    {
        Banco = h.Banco,
        CodigoRemessaRetorno = h.CodigoRetorno,
        DataGeracao = h.DataGeracao,
        DataCredito = h.DataCredito,
        NumeroSequencialArquivo = h.NumeroSequencialRetorno,
        LinhaOriginal = linha,
    };

    private static CabecalhoRetorno400 CabecalhoBradesco(HeaderRetornoBradesco400 h, string linha) => new()
    {
        Banco = h.Banco,
        CodigoRemessaRetorno = h.IdentificacaoRetorno,
        DataGeracao = h.DataGravacao,
        DataCredito = h.DataCredito,
        NumeroSequencialArquivo = int.Parse(h.NumeroAvisoBancario.ToString(CultureInfo.InvariantCulture), CultureInfo.InvariantCulture),
        LinhaOriginal = linha,
    };

    private static CabecalhoRetorno400 CabecalhoSicredi(HeaderRetornoSicredi400 h, string linha) => new()
    {
        Banco = h.Banco,
        CodigoRemessaRetorno = h.IdentificacaoRetorno,
        DataGeracao = DataAnsi(h.DataGravacao),
        NumeroSequencialArquivo = h.NumeroRetorno,
        LinhaOriginal = linha,
    };

    private static ItemRetorno400 LerRegistroIntermediario(string linha, Banco banco, int tipo, int numeroLinha) =>
        (banco.Codigo, tipo) switch
        {
            (341, 1) => ItemItau(RegistroCnab<DetalheRetornoItau400>.Ler(linha, numeroLinha), banco, linha),
            (237, 1) => ItemBradesco(RegistroCnab<DetalheRetornoBradesco400>.Ler(linha, numeroLinha), banco, linha),
            (748, 1) => ItemSicredi(RegistroCnab<DetalheRetornoSicredi400>.Ler(linha, numeroLinha), banco, linha),
            (77, 1) => RegistrosInter400.LerDetalhe(linha, banco, numeroLinha),
            (1, 7) => RetornoBancoDoBrasil400.LerDetalhe(linha, banco, numeroLinha),
            (1, 2 or 3 or 5) or (341, 4 or 5) or (237, 3) => new ItemRetorno400 { LinhaOriginal = linha, TipoRegistro = tipo },
            _ => throw new CampoCnabException($"Tipo de registro {tipo} não esperado no retorno do banco {banco.Codigo:000}.",
                "Tipo de Registro", numeroLinha, 1, 1),
        };

    private static ItemRetorno400 ItemItau(DetalheRetornoItau400 d, Banco banco, string linha) => new()
    {
        LinhaOriginal = linha,
        TipoRegistro = d.IdentificacaoRegistro,
        Sequencial = d.NumeroSequencial,
        NossoNumero = d.NossoNumero.Trim(),
        SeuNumero = d.NumeroDocumento.Trim(),
        Ocorrencia = TabelasOcorrencias400.Obter(banco, d.CodigoOcorrencia.ToString("00", CultureInfo.InvariantCulture)),
        Motivos = InterpretarMotivos(d.ErrosMensagem, banco),
        Valores = new ValoresRetorno400
        {
            ValorTitulo = d.ValorTitulo,
            ValorPago = d.ValorPago,
            ValorLiquido = d.ValorPago + d.OutrosCreditos,
            Tarifa = d.Tarifa,
            JurosMulta = d.JurosMulta,
            Desconto = d.Desconto,
            Abatimento = d.Abatimento,
            Iof = d.Iof,
            DataOcorrencia = d.DataOcorrencia,
            DataCredito = d.DataCredito,
            DataVencimento = d.DataVencimento,
        },
    };

    private static ItemRetorno400 ItemBradesco(DetalheRetornoBradesco400 d, Banco banco, string linha) => new()
    {
        LinhaOriginal = linha,
        TipoRegistro = d.IdentificacaoRegistro,
        Sequencial = d.NumeroSequencial,
        NossoNumero = d.NossoNumero.Trim(),
        SeuNumero = d.NumeroDocumento.Trim(),
        Ocorrencia = TabelasOcorrencias400.Obter(banco, d.CodigoOcorrencia.ToString("00", CultureInfo.InvariantCulture)),
        Motivos = InterpretarMotivos(d.MotivosRejeicao, banco),
        Valores = new ValoresRetorno400
        {
            ValorTitulo = d.ValorTitulo,
            ValorPago = d.ValorPago,
            ValorLiquido = d.ValorPago + d.OutrosCreditos - d.Tarifa - d.CustasProtesto,
            Tarifa = d.Tarifa + d.CustasProtesto,
            JurosMulta = d.JurosMora + d.JurosOperacao,
            Desconto = d.Desconto,
            Abatimento = d.Abatimento,
            Iof = d.Iof,
            DataOcorrencia = d.DataOcorrencia,
            DataCredito = d.DataCredito,
            DataVencimento = d.DataVencimento,
        },
    };

    private static ItemRetorno400 ItemSicredi(DetalheRetornoSicredi400 d, Banco banco, string linha) => new()
    {
        LinhaOriginal = linha,
        TipoRegistro = d.IdentificacaoRegistro,
        Sequencial = d.NumeroSequencial,
        NossoNumero = d.NossoNumero.Trim(),
        SeuNumero = d.SeuNumero.Trim(),
        Ocorrencia = TabelasOcorrencias400.Obter(banco, d.CodigoOcorrencia.ToString("00", CultureInfo.InvariantCulture)),
        Motivos = InterpretarMotivos(d.MotivoOcorrencia, banco),
        Valores = new ValoresRetorno400
        {
            ValorTitulo = d.ValorTitulo,
            ValorPago = d.ValorPago,
            ValorLiquido = d.ValorPago - d.Tarifa - d.CustasProtesto,
            Tarifa = d.Tarifa + d.CustasProtesto,
            JurosMulta = d.JurosMora + d.MultaOutros,
            Desconto = d.Desconto,
            Abatimento = d.Abatimento,
            DataOcorrencia = d.DataOcorrencia,
            DataCredito = DataAnsiNullable(d.DataPrevistaCredito),
            DataVencimento = d.DataVencimento,
        },
    };

    private static TrailerRetorno400 LerTrailer(string linha, Banco banco, int numeroLinha)
    {
        var tipo = TipoRegistro(linha, numeroLinha);
        if (tipo != Codigos400.TrailerArquivo)
        {
            throw new CampoCnabException("Última linha não é trailer de arquivo (tipo 9).", "Tipo de Registro", numeroLinha, 1, 1);
        }

        return banco.Codigo switch
        {
            341 => TrailerItau(RegistroCnab<TrailerRetornoItau400>.Ler(linha, numeroLinha), linha),
            237 => TrailerBradesco(RegistroCnab<TrailerRetornoBradesco400>.Ler(linha, numeroLinha), linha),
            748 => TrailerSicredi(RegistroCnab<TrailerRetornoSicredi400>.Ler(linha, numeroLinha), linha),
            77 => RegistrosInter400.LerTrailer(linha),
            1 => RetornoBancoDoBrasil400.LerTrailer(linha, numeroLinha),
            _ => throw new ArgumentException($"Banco {banco} sem leitor de trailer CNAB 400.", nameof(banco)),
        };
    }

    private static TrailerRetorno400 TrailerItau(TrailerRetornoItau400 t, string linha) => new()
    {
        TipoRegistro = t.IdentificacaoRegistro,
        CodigoRemessaRetorno = t.CodigoRetorno,
        NumeroSequencialArquivo = t.NumeroSequencial,
        LinhaOriginal = linha,
    };

    private static TrailerRetorno400 TrailerBradesco(TrailerRetornoBradesco400 t, string linha) => new()
    {
        TipoRegistro = t.IdentificacaoRegistro,
        CodigoRemessaRetorno = t.IdentificacaoRetorno,
        NumeroSequencialArquivo = t.NumeroSequencial,
        LinhaOriginal = linha,
    };

    private static TrailerRetorno400 TrailerSicredi(TrailerRetornoSicredi400 t, string linha) => new()
    {
        TipoRegistro = t.IdentificacaoRegistro,
        CodigoRemessaRetorno = t.IdentificacaoRetorno,
        NumeroSequencialArquivo = t.NumeroSequencial,
        LinhaOriginal = linha,
    };

    private static IReadOnlyList<OcorrenciaRetorno> InterpretarMotivos(string conteudo, Banco banco)
    {
        // Sem alocação quando não há motivo (o caso comum): os pares são
        // examinados como spans e só viram string quando são um código.
        List<OcorrenciaRetorno>? motivos = null;
        for (var i = 0; i + 1 < conteudo.Length; i += 2)
        {
            var par = conteudo.AsSpan(i, 2).Trim();
            if (par.Length == 0 || par.SequenceEqual("00") || !TodosLetraOuDigito(par))
            {
                continue;
            }

            var codigo = par.ToString();
            (motivos ??= []).Add(new OcorrenciaRetorno(
                codigo,
                TabelasOcorrencias400.ObterMotivo(banco, codigo),
                FamiliaOcorrencia.Rejeicao));
        }

        return motivos is null ? [] : motivos;
    }

    private static bool TodosLetraOuDigito(ReadOnlySpan<char> texto)
    {
        foreach (var c in texto)
        {
            if (!char.IsLetterOrDigit(c))
            {
                return false;
            }
        }

        return true;
    }

    private static DateOnly? DataAnsi(string valor) =>
        DateOnly.TryParseExact(valor, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var data)
            && data != default
                ? data
                : null;

    private static DateOnly? DataAnsiNullable(string valor) =>
        valor.Trim('0').Length == 0 ? null : DataAnsi(valor);
}
