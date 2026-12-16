namespace Cnab.Layouts.Cnab400;

using System.Collections.Frozen;
using System.Globalization;
using Cnab.Arquivo;
using Cnab.Layouts.Cnab240;
using Cnab.Layouts.Cnab400.Registros;
using Cnab.Modelo;

// Banco do Brasil, CBR643 Pos7 (novembro/2026), notas 05, 07 e 11.
// https://www.bb.com.br/docs/pub/emp/empl/dwn/Doc2628CBR643Pos7.pdf
internal static class RetornoBancoDoBrasil400
{
    internal static IReadOnlyDictionary<string, OcorrenciaRetorno> Ocorrencias { get; } = new[]
    {
        new OcorrenciaRetorno("02", "Registro do boleto confirmado", FamiliaOcorrencia.EntradaConfirmada),
        new OcorrenciaRetorno("03", "Comando recusado", FamiliaOcorrencia.EntradaRejeitada),
        new OcorrenciaRetorno("05", "Boleto liquidado sem registro", FamiliaOcorrencia.Liquidacao),
        new OcorrenciaRetorno("06", "Liquidação normal", FamiliaOcorrencia.Liquidacao),
        new OcorrenciaRetorno("07", "Liquidação parcial ou por conta", FamiliaOcorrencia.Liquidacao),
        new OcorrenciaRetorno("08", "Liquidação do saldo", FamiliaOcorrencia.Liquidacao),
        new OcorrenciaRetorno("09", "Baixa de título", FamiliaOcorrencia.Baixa),
        new OcorrenciaRetorno("10", "Solicitação de baixa", FamiliaOcorrencia.Baixa),
        new OcorrenciaRetorno("11", "Relação de boletos em aberto", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("12", "Concessão de abatimento", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("13", "Cancelamento de abatimento", FamiliaOcorrencia.Cancelamento),
        new OcorrenciaRetorno("14", "Alteração do vencimento", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("15", "Liquidação em cartório", FamiliaOcorrencia.Liquidacao),
        new OcorrenciaRetorno("16", "Alteração de juros de mora confirmada", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("19", "Recebimento da ordem de protesto", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("20", "Débito em conta", FamiliaOcorrencia.Baixa),
        new OcorrenciaRetorno("21", "Alteração do nome do pagador", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("22", "Alteração do endereço do pagador", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("23", "Encaminhamento ao cartório", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("24", "Sustação de protesto", FamiliaOcorrencia.Cancelamento),
        new OcorrenciaRetorno("25", "Isenção de juros de mora", FamiliaOcorrencia.Cancelamento),
        new OcorrenciaRetorno("26", "Alteração do número do boleto no cedente", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("28", "Manutenção de boleto vencido", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("31", "Concessão de desconto", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("32", "Desconto não concedido", FamiliaOcorrencia.Cancelamento),
        new OcorrenciaRetorno("33", "Retificação do desconto", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("34", "Mudança da data do desconto", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("35", "Cobrança de multa", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("36", "Isenção de multa", FamiliaOcorrencia.Cancelamento),
        new OcorrenciaRetorno("37", "Dispensa do indexador", FamiliaOcorrencia.Cancelamento),
        new OcorrenciaRetorno("38", "Dispensa do prazo para receber", FamiliaOcorrencia.Cancelamento),
        new OcorrenciaRetorno("39", "Alteração do prazo para recebimento", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("41", "Mudança do controle do participante", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("42", "Alteração do documento do pagador", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("44", "Cheque usado no pagamento foi devolvido", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("46", "Pagamento por cheque pendente de compensação", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("47", "Alteração do valor nominal", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("61", "QR Code Pix registrado", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("65", "Evento da duplicata em registro auxiliar", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("72", "Alteração do tipo de cobrança", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("73", "Parâmetro de pagamento parcial confirmado", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("85", "Inclusão em cadastro de inadimplentes", FamiliaOcorrencia.Informativo),
        new OcorrenciaRetorno("86", "Exclusão do cadastro de inadimplentes", FamiliaOcorrencia.Cancelamento),
        new OcorrenciaRetorno("93", "Baixa operacional", FamiliaOcorrencia.Baixa),
        new OcorrenciaRetorno("96", "Despesas de protesto", FamiliaOcorrencia.Tarifa),
        new OcorrenciaRetorno("97", "Despesas para sustar protesto", FamiliaOcorrencia.Tarifa),
        new OcorrenciaRetorno("98", "Débito antecipado de custas", FamiliaOcorrencia.Tarifa),
    }.ToFrozenDictionary(o => o.Codigo, StringComparer.Ordinal);

    internal static IReadOnlyDictionary<string, string> Motivos { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["01"] = "Identificação inválida",
        ["02"] = "Variação de carteira inválida",
        ["03"] = "Juros diários fora do domínio",
        ["04"] = "Desconto inválido",
        ["05"] = "Espécie de boleto incompatível com a carteira",
        ["06"] = "Espécie de valor invariável inválida",
        ["07"] = "Prefixo da agência usuária inválido",
        ["08"] = "Valor do boleto ou apólice inválido",
        ["09"] = "Data de vencimento inválida",
        ["10"] = "Prazo ou carteira incompatível",
        ["11"] = "Margem para desconto insuficiente",
        ["12"] = "Ausência de agência na praça do pagador",
        ["13"] = "Impedimento cadastral",
        ["14"] = "Vínculo entre pagador e sacador",
        ["15"] = "Título contra órgão público fora das condições",
        ["16"] = "Preenchimento irregular do título",
        ["17"] = "Título com rasura",
        ["18"] = "Endereço do pagador incompleto ou não localizado",
        ["19"] = "Código do cedente inválido",
        ["20"] = "Nome ou endereço do cliente ausente",
        ["21"] = "Carteira inválida",
        ["22"] = "Quantidade de valor variável inválida",
        ["23"] = "Nosso número fora da faixa",
        ["24"] = "Abatimento inválido",
        ["25"] = "Novo número do boleto do cedente inválido",
        ["26"] = "IOF do seguro inválido",
        ["27"] = "Nome do pagador ou do cedente inválido",
        ["28"] = "Alteração do vencimento com data inválida",
        ["29"] = "Endereço ausente",
        ["30"] = "Boleto já liquidado",
        ["31"] = "Número do borderô inválido",
        ["32"] = "Nome do autorizado inválido",
        ["33"] = "Nosso número duplicado",
        ["34"] = "Número da prestação inválido",
        ["35"] = "Percentual do desconto inválido",
        ["36"] = "Prazo para protesto inválido",
        ["37"] = "Data de emissão inválida",
        ["38"] = "Vencimento anterior à emissão",
        ["39"] = "Alteração indevida para a carteira",
        ["40"] = "Moeda inválida",
        ["41"] = "Abatimento recusado",
        ["42"] = "CEP e UF inválidos ou incompatíveis",
        ["43"] = "Unidade variável não compatível com a emissão",
        ["44"] = "Dados para débito ao pagador inválidos",
        ["45"] = "Carteira ou variação encerrada",
        ["46"] = "Convênio encerrado",
        ["47"] = "Valor do título diverge do informado",
        ["48"] = "Motivo da baixa inválido para a carteira",
        ["49"] = "Abatimento a cancelar ausente no boleto",
        ["50"] = "Instrução incompatível com a carteira",
        ["51"] = "Código do convenente inválido",
        ["52"] = "Abatimento igual ou superior ao título",
        ["53"] = "Título já na situação solicitada",
        ["54"] = "Prazo permitido para a conta 1 excedido",
        ["55"] = "Novo vencimento fora dos limites da carteira",
        ["56"] = "Título pertence a outro convenente",
        ["57"] = "Variação incompatível com a carteira",
        ["58"] = "Impossível aplicar variação única à carteira",
        ["59"] = "Título vencido em transferência à carteira 51",
        ["60"] = "Prazo superior a 179 dias na carteira 51",
        ["61"] = "Título já fichado para protesto",
        ["62"] = "Situação de débito incompatível com o código de responsabilidade",
        ["63"] = "DV do nosso número inválido",
        ["64"] = "Situação impede débito ou baixa",
        ["65"] = "Ordem de não protestar impede envio ao cartório",
        ["66"] = "Documento do pagador inválido",
        ["67"] = "Título ou carnê rejeitado",
        ["69"] = "Valor ou percentual de juros inválido",
        ["70"] = "Boleto já isento de juros",
        ["71"] = "Código de juros inválido",
        ["72"] = "Prefixo da agência cobradora inválido",
        ["73"] = "Controle do participante inválido",
        ["74"] = "Cliente sem cadastro no CIOPE",
        ["75"] = "Prazo limite para receber boleto vencido inválido",
        ["76"] = "Prazo no CIOPE expirado",
        ["77"] = "Título vencido transferido para a conta 1",
        ["80"] = "Nosso número inválido",
        ["81"] = "Data para conceder desconto inválida",
        ["82"] = "CEP do pagador inválido",
        ["83"] = "Carteira ou variação não localizada para o cedente",
        ["84"] = "Boleto não localizado ou baixado por protesto",
        ["85"] = "Parâmetro de liquidação parcial recusado",
        ["86"] = "Alteração indevida para a carteira",
        ["87"] = "Código de movimento inválido",
        ["89"] = "Alteração de dados do pagador recusada",
        ["99"] = "Outros motivos",
    }.ToFrozenDictionary(StringComparer.Ordinal);

    internal static CabecalhoRetorno400 LerCabecalho(string linha)
    {
        var header = RegistroCnab<HeaderRetornoBancoDoBrasil400>.Ler(linha, 1);
        return new CabecalhoRetorno400
        {
            Banco = header.Banco,
            CodigoRemessaRetorno = header.CodigoRetorno,
            DataGeracao = header.DataGeracao,
            NumeroSequencialArquivo = header.NumeroRetorno,
            LinhaOriginal = linha,
        };
    }

    internal static ItemRetorno400 LerDetalhe(string linha, Banco banco, int numeroLinha)
    {
        var detalhe = RegistroCnab<DetalheRetornoBancoDoBrasil400>.Ler(linha, numeroLinha);
        var comando = detalhe.Comando.ToString("00", CultureInfo.InvariantCulture);
        if (!Ocorrencias.TryGetValue(comando, out var ocorrencia))
        {
            throw new CampoCnabException($"Comando {comando} não catalogado para {banco}.", "Comando", numeroLinha, 109, 2);
        }

        var natureza = detalhe.Natureza.ToString("00", CultureInfo.InvariantCulture);
        var motivos = comando == "03" && detalhe.Natureza != 0
            ? new[] { new OcorrenciaRetorno(natureza, Motivos.GetValueOrDefault(natureza, $"Motivo BB {natureza}"), FamiliaOcorrencia.Rejeicao) }
            : [];
        var valorLiquido = detalhe.DebitoCredito switch
        {
            0 => 0m,
            1 => -detalhe.ValorLancamento,
            2 => detalhe.ValorLancamento,
            _ => throw new CampoCnabException("Indicativo deve ser 0, 1 ou 2.", "Indicativo de Débito/Crédito", numeroLinha, 319, 1),
        };

        return new ItemRetorno400
        {
            LinhaOriginal = linha,
            TipoRegistro = detalhe.TipoRegistro,
            Sequencial = detalhe.Sequencial,
            NossoNumero = detalhe.NossoNumero,
            SeuNumero = detalhe.SeuNumero,
            Ocorrencia = ocorrencia,
            Motivos = motivos,
            Valores = new ValoresRetorno400
            {
                ValorTitulo = detalhe.ValorTitulo,
                ValorPago = detalhe.ValorPago,
                ValorLiquido = valorLiquido,
                Tarifa = detalhe.Tarifa + detalhe.OutrasDespesas,
                JurosMulta = detalhe.JurosMora,
                Iof = detalhe.Iof,
                Abatimento = detalhe.Abatimento,
                Desconto = detalhe.Desconto,
                DataOcorrencia = detalhe.DataOcorrencia,
                DataCredito = detalhe.DataCredito,
                DataVencimento = detalhe.DataVencimento,
            },
        };
    }

    internal static TrailerRetorno400 LerTrailer(string linha, int numeroLinha)
    {
        var trailer = RegistroCnab<TrailerRetornoBancoDoBrasil400>.Ler(linha, numeroLinha);
        if (trailer.CodigoRetorno != Codigos400.Retorno || trailer.Banco != 1)
        {
            throw new CampoCnabException("Trailer CBR643 deve começar com 9201001.", "Controle do Trailer", numeroLinha, 1, 7);
        }

        return new TrailerRetorno400
        {
            TipoRegistro = trailer.TipoRegistro,
            CodigoRemessaRetorno = trailer.CodigoRetorno,
            NumeroSequencialArquivo = trailer.Sequencial,
            LinhaOriginal = linha,
        };
    }
}
