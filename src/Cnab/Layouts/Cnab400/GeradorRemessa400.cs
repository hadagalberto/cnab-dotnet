namespace Cnab.Layouts.Cnab400;

using System.Globalization;
using Cnab.Arquivo;
using Cnab.Bancos;
using Cnab.Layouts.Cnab400.Registros;
using Cnab.Modelo;

/// <summary>
/// Geração de arquivos de remessa CNAB 400 de cobrança. Cada banco tem um
/// conjunto de registros declarativos próprios, com as posições extraídas do
/// manual oficial citado em <c>docs/layouts.md</c>. Nenhum campo é deixado em
/// branco por omissão: os valores fixos publicados são escritos explicitamente.
/// </summary>
public static class GeradorRemessa400
{
    /// <summary>Gera o conteúdo completo do arquivo, com delimitadores de linha.</summary>
    /// <param name="remessa">Dados da remessa.</param>
    /// <returns>Conteúdo do arquivo.</returns>
    public static string Gerar(Remessa400 remessa) =>
        EscritorDeArquivo.Montar(GerarLinhas(remessa), remessa.OpcoesArquivo);

    /// <summary>
    /// Gera o arquivo direto num <see cref="TextWriter"/>, sem montar o
    /// conteúdo inteiro numa string. As linhas são validadas e geradas antes
    /// da primeira escrita, então um erro de validação não deixa arquivo pela
    /// metade. Para gravar em disco use
    /// <see cref="CnabEncoding.AbrirEscritor(string)"/> (Latin-1).
    /// </summary>
    /// <param name="remessa">Dados da remessa.</param>
    /// <param name="destino">Escritor de destino; não é fechado.</param>
    public static void Gerar(Remessa400 remessa, TextWriter destino)
    {
        ArgumentNullException.ThrowIfNull(remessa);
        ArgumentNullException.ThrowIfNull(destino);
        EscritorDeArquivo.Escrever(GerarLinhas(remessa), destino, remessa.OpcoesArquivo);
    }

    /// <summary>Gera as linhas de 400 posições, sem delimitadores.</summary>
    /// <param name="remessa">Dados da remessa.</param>
    /// <returns>Linhas na ordem header, títulos, trailer.</returns>
    public static IReadOnlyList<string> GerarLinhas(Remessa400 remessa)
    {
        ArgumentNullException.ThrowIfNull(remessa);
        Validar(remessa);
        return remessa.Banco.Codigo switch
        {
            341 => GerarItau(remessa),
            237 => GerarBradesco(remessa),
            748 => GerarSicredi(remessa),
            77 => GerarInter(remessa),
            1 => GerarBancoDoBrasil(remessa),
            _ => throw new ArgumentException(
                $"Banco {remessa.Banco} não tem remessa CNAB 400 implementada neste marco.", nameof(remessa)),
        };
    }

    private static IReadOnlyList<string> GerarItau(Remessa400 remessa)
    {
        var conta = remessa.Cedente.Conta;
        var agencia = Digitos(conta.Agencia, 4, "Agência");
        var numeroConta = Digitos(conta.Conta, 5, "Conta");
        var linhas = new List<string>
        {
            RegistroCnab<HeaderRemessaItau400>.Escrever(new HeaderRemessaItau400
            {
                Agencia = int.Parse(agencia, CultureInfo.InvariantCulture),
                Conta = int.Parse(numeroConta, CultureInfo.InvariantCulture),
                DacAgenciaConta = Itau.CalcularDacAgenciaConta(agencia, numeroConta),
                NomeEmpresa = remessa.Cedente.Nome,
                DataGeracao = remessa.DataGeracao,
                NumeroSequencial = 1,
            }),
        };

        var sequencial = 1;
        foreach (var titulo in remessa.Titulos)
        {
            titulo.Validar();
            sequencial++;
            var carteira = Digitos(titulo.Carteira, 3, "Carteira");
            var nossoNumero = Digitos(titulo.NossoNumero, 8, "Nosso Número");
            var endereco = titulo.Pagador.Endereco;
            var instrucaoItau = ProtestoItau(titulo.Protesto);
            linhas.Add(RegistroCnab<DetalheRemessaItau400>.Escrever(new DetalheRemessaItau400
            {
                TipoInscricaoEmpresa = remessa.Cedente.Documento.TipoInscricao,
                NumeroInscricaoEmpresa = remessa.Cedente.Documento.Digitos,
                Agencia = int.Parse(agencia, CultureInfo.InvariantCulture),
                Conta = int.Parse(numeroConta, CultureInfo.InvariantCulture),
                DacAgenciaConta = Itau.CalcularDacAgenciaConta(agencia, numeroConta),
                UsoEmpresa = titulo.NumeroDocumento,
                NossoNumero = nossoNumero,
                NumeroCarteira = int.Parse(carteira, CultureInfo.InvariantCulture),
                CodigoCarteira = CodigoCarteiraItau(carteira),
                CodigoOcorrencia = remessa.CodigoMovimentoEntrada,
                NumeroDocumento = titulo.NumeroDocumento,
                DataVencimento = titulo.DataVencimento,
                Valor = titulo.Valor,
                Especie = Codigos400.CodigoEspecie(Codigos400.EspeciesItau, titulo.Especie, "Itaú (nota 10)")
                    .ToString("00", CultureInfo.InvariantCulture),
                Aceite = titulo.Aceite ? "A" : "N",
                DataEmissao = titulo.DataEmissao,
                Juros = JurosDiarioEmReais(titulo),
                DataLimiteDesconto = titulo.Desconto?.DataLimite,
                Desconto = titulo.Desconto?.Valor ?? 0m,
                Abatimento = titulo.Abatimento ?? 0m,
                TipoInscricaoPagador = titulo.Pagador.Documento.TipoInscricao,
                NumeroInscricaoPagador = titulo.Pagador.Documento.Digitos,
                NomePagador = titulo.Pagador.Nome,
                LogradouroPagador = endereco?.Logradouro ?? string.Empty,
                BairroPagador = endereco?.Bairro ?? string.Empty,
                CepPagador = endereco is null ? 0 : int.Parse(Digitos(endereco.Cep, 8, "CEP"), CultureInfo.InvariantCulture),
                CidadePagador = endereco?.Cidade ?? string.Empty,
                UfPagador = endereco?.Uf ?? string.Empty,
                SacadorAvalista = titulo.SacadorAvalista?.Nome ?? string.Empty,
                Instrucao1 = instrucaoItau.Codigo,
                PrazoDias = instrucaoItau.Dias,
                NumeroSequencial = sequencial,
            }));

            if (titulo.Multa is not null)
            {
                sequencial++;
                linhas.Add(RegistroCnab<RegistroMultaRemessaItau400>.Escrever(new RegistroMultaRemessaItau400
                {
                    CodigoMulta = titulo.Multa.Tipo == TipoMulta.Valor ? 1 : 2,
                    DataMulta = titulo.Multa.DataInicio,
                    ValorMulta = titulo.Multa.Valor,
                    NumeroSequencial = sequencial,
                }));
            }
        }

        linhas.Add(RegistroCnab<TrailerRemessaItau400>.Escrever(new TrailerRemessaItau400
        {
            NumeroSequencial = sequencial + 1,
        }));
        return linhas;
    }

    private static IReadOnlyList<string> GerarBradesco(Remessa400 remessa)
    {
        var conta = remessa.Cedente.Conta;
        var linhas = new List<string>
        {
            RegistroCnab<HeaderRemessaBradesco400>.Escrever(new HeaderRemessaBradesco400
            {
                CodigoEmpresa = long.Parse(
                    DigitosSemDescarte(remessa.CodigoBeneficiario, 20, "Código da Empresa"),
                    CultureInfo.InvariantCulture),
                NomeEmpresa = remessa.Cedente.Nome,
                DataGravacao = remessa.DataGeracao,
                NumeroSequencialRemessa = remessa.NumeroRemessa,
                NumeroSequencial = 1,
            }),
        };

        var sequencial = 1;
        foreach (var titulo in remessa.Titulos)
        {
            titulo.Validar();
            sequencial++;
            var carteira = Digitos(titulo.Carteira, 2, "Carteira");
            var nossoNumero = Bradesco.ComporNossoNumero(carteira, Digitos(titulo.NossoNumero, 11, "Nosso Número"));
            var endereco = titulo.Pagador.Endereco;
            var protestoBradesco = ProtestoBradesco(titulo.Protesto);
            linhas.Add(RegistroCnab<DetalheRemessaBradesco400>.Escrever(new DetalheRemessaBradesco400
            {
                Carteira = int.Parse(carteira, CultureInfo.InvariantCulture),
                AgenciaBeneficiaria = int.Parse(Digitos(conta.Agencia, 5, "Agência"), CultureInfo.InvariantCulture),
                ContaCorrente = int.Parse(Digitos(conta.Conta, 7, "Conta"), CultureInfo.InvariantCulture),
                DvConta = int.Parse(Digito(conta.DvConta), CultureInfo.InvariantCulture),
                ControleParticipante = titulo.NumeroDocumento,
                CondicaoEmissao = remessa.CondicaoEmissaoBradesco,
                IdentificativoMulta = titulo.Multa is null ? 0 : 2,
                PercentualMulta = MultaPercentualBradesco(titulo),
                NossoNumero = nossoNumero,
                CodigoOcorrencia = remessa.CodigoMovimentoEntrada,
                NumeroDocumento = titulo.NumeroDocumento,
                DataVencimento = titulo.DataVencimento,
                Valor = titulo.Valor,
                Especie = Codigos400.Especies[titulo.Especie],
                DataEmissao = titulo.DataEmissao,
                Instrucao1 = protestoBradesco.Instrucao,
                Instrucao2 = protestoBradesco.Dias,
                ValorMoraDia = JurosDiarioEmReais(titulo),
                DataLimiteDesconto = titulo.Desconto?.DataLimite,
                Desconto = titulo.Desconto?.Valor ?? 0m,
                Abatimento = titulo.Abatimento ?? 0m,
                TipoInscricaoPagador = titulo.Pagador.Documento.TipoInscricao,
                NumeroInscricaoPagador = titulo.Pagador.Documento.Digitos,
                NomePagador = titulo.Pagador.Nome,
                EnderecoPagador = endereco is null ? string.Empty : $"{endereco.Logradouro}, {endereco.Bairro}",
                CepPagador = endereco?.Cep ?? string.Empty,
                NomeCedente = remessa.Cedente.Nome,
                CnpjCedente = remessa.Cedente.Documento.Digitos,
                NumeroSequencial = sequencial,
            }));

            if (titulo.Instrucoes.Count > 0)
            {
                sequencial++;
                linhas.Add(RegistroCnab<MensagemRemessaBradesco400>.Escrever(new MensagemRemessaBradesco400
                {
                    Mensagem1 = titulo.Instrucoes.Count > 0 ? titulo.Instrucoes[0] : string.Empty,
                    Mensagem2 = titulo.Instrucoes.Count > 1 ? titulo.Instrucoes[1] : string.Empty,
                    Mensagem3 = titulo.Instrucoes.Count > 2 ? titulo.Instrucoes[2] : string.Empty,
                    Mensagem4 = titulo.Instrucoes.Count > 3 ? titulo.Instrucoes[3] : string.Empty,
                    Carteira = carteira,
                    Agencia = Digitos(conta.Agencia, 5, "Agência"),
                    Conta = Digitos(conta.Conta, 7, "Conta"),
                    DvConta = Digito(conta.DvConta),
                    NossoNumero = novoNumeroSemDv(nossoNumero, 11),
                    DvNossoNumero = novoNumeroDv(nossoNumero),
                    NumeroSequencial = sequencial,
                }));
            }
        }

        linhas.Add(RegistroCnab<TrailerRemessaBradesco400>.Escrever(new TrailerRemessaBradesco400
        {
            NumeroSequencial = sequencial + 1,
        }));
        return linhas;
    }

    /// <summary>
    /// Nosso número Sicredi (posições 48-56): 8 dígitos (ano + byte +
    /// sequencial) + DV módulo 11 calculado sobre cooperativa, posto e código
    /// do beneficiário — o mesmo contrato do gerador CNAB 240. Com 8 dígitos o
    /// DV é calculado; com 9 ele é conferido quando os dados da cooperativa
    /// estão disponíveis. Plano de melhorias 2026-12, item 5: antes, uma base
    /// de 8 dígitos era só preenchida com zero à esquerda ("026200002" em vez
    /// de "262000024"), divergência apontada pela verificação cruzada com a
    /// BoletoNetCore.
    /// </summary>
    private static string NossoNumeroSicredi(Remessa400 remessa, string informado)
    {
        var nn = new string([.. informado.Where(char.IsAsciiDigit)]);
        var dados = remessa.Cedente.DadosCooperativa;
        var cooperativa = Primeiro(remessa.Cooperativa, dados?.Cooperativa);
        var posto = Primeiro(remessa.Posto, dados?.Posto);
        var codigo = Primeiro(remessa.CodigoBeneficiario, dados?.CodigoBeneficiario);
        var temDados = cooperativa.Length > 0 && posto.Length > 0 && codigo.Length > 0;

        switch (nn.Length)
        {
            case 8 when temDados:
                return nn + Sicredi.CalcularDvNossoNumero(cooperativa, posto, codigo, nn)
                    .ToString(CultureInfo.InvariantCulture);
            case 9 when !temDados:
                return nn;
            case 9 when Sicredi.CalcularDvNossoNumero(cooperativa, posto, codigo, nn[..8]) == nn[8] - '0':
                return nn;
            case 9:
                throw new ArgumentException(
                    $"DV do nosso número Sicredi '{nn}' não confere com cooperativa/posto/beneficiário.", "NossoNumero");
            case 8:
                throw new ArgumentException(
                    "Nosso número Sicredi com 8 dígitos exige cooperativa, posto e código do beneficiário "
                        + "(Remessa400 ou Cedente.DadosCooperativa) para calcular o DV.", "NossoNumero");
            default:
                throw new ArgumentException(
                    "Nosso número Sicredi deve ter 8 dígitos (sem DV) ou 9 (com DV).", "NossoNumero");
        }
    }

    private static string Primeiro(string valor, string? alternativa) =>
        valor.Length > 0 ? valor : alternativa ?? string.Empty;

    private static IReadOnlyList<string> GerarSicredi(Remessa400 remessa)
    {
        var linhas = new List<string>
        {
            RegistroCnab<HeaderRemessaSicredi400>.Escrever(new HeaderRemessaSicredi400
            {
                CodigoBeneficiario = Digitos(remessa.CodigoBeneficiario, 5, "Código do Beneficiário"),
                DocumentoBeneficiario = remessa.Cedente.Documento.Digitos,
                DataGeracao = DataAnsi(remessa.DataGeracao),
                NumeroRemessa = remessa.NumeroRemessa,
                NumeroSequencial = 1,
            }),
        };

        var sequencial = 1;
        foreach (var titulo in remessa.Titulos)
        {
            titulo.Validar();
            sequencial++;
            var nossoNumero = NossoNumeroSicredi(remessa, titulo.NossoNumero);
            var endereco = titulo.Pagador.Endereco;
            var protesto = ProtestoSicredi(titulo.Protesto);
            linhas.Add(RegistroCnab<DetalheRemessaSicredi400>.Escrever(new DetalheRemessaSicredi400
            {
                DataInicioJuros = titulo.Juros is null ? Zeros(8) : DataAnsi(titulo.Juros.DataInicio),
                DataInicioMulta = titulo.Multa is null ? Zeros(8) : DataAnsi(titulo.Multa.DataInicio),
                NossoNumero = nossoNumero,
                DataInstrucao = DataAnsi(remessa.DataGeracao),
                // Posição 19: "A" = 161-173 em reais, "B" = percentual. Todo
                // juro vai como "A" com o valor por dia em reais: o percentual
                // era gravado cru tanto para taxa diária quanto mensal, então
                // uma das duas saía 30 vezes errada. O manual CNAB 400 do
                // Sicredi não pôde ser aberto (HTTP 403 em 2026-12-03);
                // BoletoNetCore e br_boleto tratam "B" como taxa diária. O tipo
                // "A" não depende dessa leitura. Sem juros, mantém "B" com zero.
                TipoJuros = titulo.Juros is null ? "B" : "A",
                TipoMulta = titulo.Multa?.Tipo is TipoMulta.Valor ? "A" : "B",
                DescontoAntecipacao = 0m,
                MultaPercentual = titulo.Multa is { Tipo: TipoMulta.Percentual } multa ? multa.Valor : 0m,
                MultaValor = titulo.Multa is { Tipo: TipoMulta.Valor } multaValor ? multaValor.Valor : 0m,
                Instrucao = remessa.CodigoMovimentoEntrada,
                SeuNumero = titulo.NumeroDocumento,
                DataVencimento = titulo.DataVencimento,
                Valor = titulo.Valor,
                Especie = "A",
                Aceite = titulo.Aceite ? "S" : "N",
                DataEmissao = titulo.DataEmissao,
                InstrucaoProtesto = protesto.Protestar ? 6 : 0,
                DiasProtesto = protesto.Protestar ? titulo.Protesto!.Dias : 0,
                JurosDia = JurosDiarioEmReais(titulo),
                DataLimiteDesconto = titulo.Desconto?.DataLimite,
                Desconto = titulo.Desconto?.Valor ?? 0m,
                InstrucaoNegativacao = protesto.Negativar ? 6 : 0,
                DiasNegativacao = protesto.Negativar ? titulo.Protesto!.Dias : 0,
                Abatimento = titulo.Abatimento ?? 0m,
                TipoInscricaoPagador = titulo.Pagador.Documento.TipoInscricao,
                DocumentoPagador = titulo.Pagador.Documento.Digitos,
                NomePagador = titulo.Pagador.Nome,
                EnderecoPagador = endereco is null ? string.Empty : $"{endereco.Logradouro} {endereco.Bairro}",
                CepPagador = endereco?.Cep ?? string.Empty,
                CodigoPagadorCooperativa = Zeros(5),
                CodigoPagadorCliente = Zeros(5),
                DocumentoBeneficiarioFinal = titulo.SacadorAvalista?.Documento.Digitos ?? string.Empty,
                NomeBeneficiarioFinal = titulo.SacadorAvalista?.Nome ?? string.Empty,
                NumeroSequencial = sequencial,
            }));
        }

        linhas.Add(RegistroCnab<TrailerRemessaSicredi400>.Escrever(new TrailerRemessaSicredi400
        {
            CodigoBeneficiario = Digitos(remessa.CodigoBeneficiario, 5, "Código do Beneficiário"),
            NumeroSequencial = sequencial + 1,
        }));
        return linhas;
    }

    private static IReadOnlyList<string> GerarInter(Remessa400 remessa)
    {
        // O layout de remessa CNAB 400 do Inter é implementado em
        // RegistrosInter400; o manual oficial é citado em docs/layouts.md.
        return RegistrosInter400.Gerar(remessa);
    }

    /// <summary>
    /// Banco do Brasil, convênio de 7 dígitos (manual "Layout de Arquivo
    /// Remessa CNAB400", março/2018, CBR641). Registro 0, um registro 7 por
    /// título, registro 5 (serviço 99) quando há multa e registro 9.
    /// </summary>
    private static IReadOnlyList<string> GerarBancoDoBrasil(Remessa400 remessa)
    {
        var conta = remessa.Cedente.Conta;
        var agencia = int.Parse(Digitos(conta.Agencia, 4, "Agência"), CultureInfo.InvariantCulture);
        var numeroConta = long.Parse(Digitos(conta.Conta, 8, "Conta"), CultureInfo.InvariantCulture);
        var convenio = ConvenioBb(remessa.ConvenioBb, "Convênio BB");
        var lider = string.IsNullOrWhiteSpace(remessa.ConvenioLiderBb)
            ? convenio
            : ConvenioBb(remessa.ConvenioLiderBb, "Convênio líder BB");
        var dvAgencia = DvBb(conta.DvAgencia, "DV da agência");
        var dvConta = DvBb(conta.DvConta, "DV da conta");
        var variacao = int.Parse(Digitos(remessa.VariacaoCarteiraBb, 3, "Variação da carteira BB"), CultureInfo.InvariantCulture);
        if (variacao == 0)
        {
            throw new ArgumentException(
                "Informe a variação da carteira (VariacaoCarteiraBb), fornecida pelo Banco do Brasil (nota 02).",
                nameof(remessa));
        }

        var linhas = new List<string>
        {
            RegistroCnab<HeaderRemessaBancoDoBrasil400>.Escrever(new HeaderRemessaBancoDoBrasil400
            {
                Agencia = agencia,
                DvAgencia = dvAgencia,
                Conta = numeroConta,
                DvConta = dvConta,
                NomeBeneficiario = remessa.Cedente.Nome,
                DataGravacao = remessa.DataGeracao,
                SequencialRemessa = remessa.NumeroSequencialArquivo,
                ConvenioLider = int.Parse(lider, CultureInfo.InvariantCulture),
            }),
        };

        var sequencial = 1;
        foreach (var titulo in remessa.Titulos)
        {
            titulo.Validar();
            sequencial++;
            var carteira = CarteiraBb(titulo.Carteira);
            var (instrucao, diasProtesto) = ProtestoBb(titulo.Protesto);
            var endereco = titulo.Pagador.Endereco;
            linhas.Add(RegistroCnab<DetalheRemessaBancoDoBrasil400>.Escrever(new DetalheRemessaBancoDoBrasil400
            {
                TipoInscricaoBeneficiario = remessa.Cedente.Documento.TipoInscricao,
                InscricaoBeneficiario = remessa.Cedente.Documento.Digitos,
                Agencia = agencia,
                DvAgencia = dvAgencia,
                Conta = numeroConta,
                DvConta = dvConta,
                Convenio = int.Parse(convenio, CultureInfo.InvariantCulture),
                CodigoControleEmpresa = titulo.NumeroDocumento,
                NossoNumero = NossoNumeroBb(convenio, carteira, titulo.NossoNumero),
                IndicativoSacador = titulo.SacadorAvalista is null ? string.Empty : "A",
                VariacaoCarteira = variacao,
                Carteira = carteira,
                Comando = remessa.CodigoMovimentoEntrada,
                SeuNumero = titulo.NumeroDocumento,
                DataVencimento = titulo.DataVencimento,
                Valor = titulo.Valor,
                Especie = Codigos400.CodigoEspecie(Codigos400.EspeciesBancoDoBrasil, titulo.Especie, "Banco do Brasil (nota 07)"),
                Aceite = titulo.Aceite ? "A" : "N",
                DataEmissao = titulo.DataEmissao,
                Instrucao1 = instrucao,
                JurosDia = JurosDiarioEmReais(titulo),
                DataLimiteDesconto = titulo.Desconto?.DataLimite,
                Desconto = titulo.Desconto?.Valor ?? 0m,
                Abatimento = titulo.Abatimento ?? 0m,
                TipoInscricaoPagador = titulo.Pagador.Documento.TipoInscricao,
                InscricaoPagador = titulo.Pagador.Documento.Digitos,
                NomePagador = titulo.Pagador.Nome,
                EnderecoPagador = endereco?.Logradouro ?? string.Empty,
                BairroPagador = endereco?.Bairro ?? string.Empty,
                CepPagador = endereco is null ? 0 : int.Parse(Digitos(endereco.Cep, 8, "CEP"), CultureInfo.InvariantCulture),
                CidadePagador = endereco?.Cidade ?? string.Empty,
                UfPagador = endereco?.Uf ?? string.Empty,
                ObservacoesOuSacador = titulo.SacadorAvalista is { } sacador
                    ? SacadorBb(sacador)
                    : string.Join(' ', titulo.Instrucoes),
                DiasProtesto = diasProtesto,
                NumeroSequencial = sequencial,
            }));

            if (titulo.Multa is not null)
            {
                sequencial++;
                linhas.Add(RegistroCnab<MultaRemessaBancoDoBrasil400>.Escrever(new MultaRemessaBancoDoBrasil400
                {
                    CodigoMulta = titulo.Multa.Tipo == TipoMulta.Valor ? 1 : 2,
                    DataInicio = titulo.Multa.DataInicio,
                    Valor = titulo.Multa.Valor,
                    NumeroSequencial = sequencial,
                }));
            }
        }

        linhas.Add(RegistroCnab<TrailerRemessaBancoDoBrasil400>.Escrever(new TrailerRemessaBancoDoBrasil400
        {
            NumeroSequencial = sequencial + 1,
        }));
        return linhas;
    }

    // Nota 02: os DVs são fornecidos pelo BB (podem ser "X").
    private static string DvBb(string? valor, string nome) =>
        valor is { Length: 1 } && char.IsLetterOrDigit(valor[0])
            ? valor.ToUpperInvariant()
            : throw new ArgumentException($"{nome} do BB deve ter 1 posição (nota 02); recebido '{valor}'.", nome);

    private static string ConvenioBb(string valor, string nome)
    {
        var digitos = Digitos(valor, 7, nome);
        if (digitos[0] == '0')
        {
            throw new ArgumentException(
                $"{nome} deve ter 7 dígitos (convênios acima de 1.000.000); recebido '{valor}'.", nome);
        }

        return digitos;
    }

    // Nota 25: 11, 12, 17, 31 e 51; a nota 06 cita também a 15.
    private static int CarteiraBb(string carteira) => carteira.Trim() switch
    {
        "11" or "12" or "15" or "17" or "31" or "51" => int.Parse(carteira, CultureInfo.InvariantCulture),
        _ => throw new ArgumentException(
            $"Carteira BB '{carteira}' não prevista nas notas 06 e 25 do manual CNAB 400 (11, 12, 15, 17, 31, 51).",
            nameof(carteira)),
    };

    /// <summary>
    /// Nota 06: carteiras 11, 31 e 51 preenchem com zeros; nas 12, 15 e 17 a
    /// numeração pela empresa é convênio (64-70) + sequencial de 10 dígitos
    /// (71-80), sem DV; zeros quando a numeração é do banco.
    /// </summary>
    private static string NossoNumeroBb(string convenio, int carteira, string informado)
    {
        var digitos = Digitos(informado, 17, "Nosso Número");
        var zerado = digitos.All(static c => c == '0');
        if (carteira is 11 or 31 or 51)
        {
            return zerado
                ? digitos
                : throw new ArgumentException(
                    $"Na carteira {carteira} do BB o nosso número é preenchido com zeros (nota 06); recebido '{informado}'.",
                    nameof(informado));
        }

        if (zerado)
        {
            return digitos;
        }

        var semZeros = digitos.TrimStart('0');
        if (semZeros.Length <= 10)
        {
            return convenio + semZeros.PadLeft(10, '0');
        }

        return digitos.StartsWith(convenio, StringComparison.Ordinal)
            ? digitos
            : throw new ArgumentException(
                $"Nosso número BB de 17 dígitos deve começar com o convênio {convenio} (nota 06); recebido '{informado}'.",
                nameof(informado));
    }

    /// <summary>
    /// Itaú CNAB 400 (jan/2017), nota 11: "34" protestar após XX dias
    /// corridos, "66" entrada em negativação expressa, "10" não protestar;
    /// obs. (A): a quantidade de dias vai em 392-393. Antes a instrução ficava
    /// em branco e o pedido de protesto se perdia. Sem protesto, a instrução
    /// segue em branco (a nota não tem código "00"). Sustar protesto (18) e
    /// excluir/cancelar negativação (68/69) são instruções de alteração, não
    /// de entrada: cancelamento é rejeitado.
    /// </summary>
    private static (string Codigo, int Dias) ProtestoItau(Protesto? protesto) => protesto?.Tipo switch
    {
        null => (string.Empty, 0),
        TipoProtesto.Nenhum => ("10", 0),
        TipoProtesto.ProtestarDiasCorridos => ("34", protesto.Dias),
        TipoProtesto.NegativarDiasCorridos => ("66", protesto.Dias),
        _ => throw new ArgumentException(
            "Itaú CNAB 400 não tem instrução de entrada para cancelar protesto/negativação (nota 11); "
            + "use a instrução de alteração 18 (sustar protesto) ou 68/69 (negativação).",
            nameof(protesto)),
    };

    /// <summary>
    /// Bradesco CNAB 400, 157-158 e 159-160. O manual (4008.524.0121) deu
    /// HTTP 403 em 2026-12-03; a fonte é a implementação laravel-boleto:
    /// "06" protestar com os dias em 159-160, "00"/"00" sem instrução. Antes
    /// qualquer protesto (inclusive Nenhum, negativar e cancelar) saía "06"
    /// sem prazo. Negativação e cancelamento não têm fonte e são rejeitados.
    /// </summary>
    private static (int Instrucao, int Dias) ProtestoBradesco(Protesto? protesto) => protesto?.Tipo switch
    {
        null or TipoProtesto.Nenhum => (0, 0),
        TipoProtesto.ProtestarDiasCorridos => (6, protesto.Dias),
        _ => throw new ArgumentException(
            $"Bradesco CNAB 400: {protesto.Tipo} não tem instrução conhecida em 157-160 (manual não acessível; "
            + "só '06' protestar foi conferido).",
            nameof(protesto)),
    };

    /// <summary>
    /// Sicredi CNAB 400: protesto em 157-160 ("06" + dias, como BoletoNetCore
    /// e laravel-boleto) ou negativação em 193-196, nunca os dois (portal
    /// Sicredi 240, 36.3P: "Não é possível protestar e negativar um título ao
    /// mesmo tempo"). Antes negativar gravava também o protesto. Cancelamento
    /// é instrução de alteração, rejeitado na entrada.
    /// </summary>
    private static (bool Protestar, bool Negativar) ProtestoSicredi(Protesto? protesto) => protesto?.Tipo switch
    {
        null or TipoProtesto.Nenhum => (false, false),
        TipoProtesto.ProtestarDiasCorridos => (true, false),
        TipoProtesto.NegativarDiasCorridos => (false, true),
        _ => throw new ArgumentException(
            "Sicredi CNAB 400 não tem instrução de entrada para cancelar protesto/negativação; "
            + "envie a instrução de sustação/exclusão.",
            nameof(protesto)),
    };

    /// <summary>
    /// Nota 09 (comando 01): 10, 15, 20, 25, 30 e 45 dias corridos têm código
    /// próprio; 6 a 29, 35 ou 40 dias corridos usam a instrução 06 com o prazo
    /// em 392-393 (notas 12 e 34); "07" = não protestar; "00" = ausência de
    /// instruções.
    /// </summary>
    private static (int Instrucao, string Dias) ProtestoBb(Protesto? protesto)
    {
        if (protesto is null)
        {
            return (0, string.Empty);
        }

        return protesto.Tipo switch
        {
            TipoProtesto.Nenhum => (7, string.Empty),
            TipoProtesto.ProtestarDiasCorridos when protesto.Dias is 10 or 15 or 20 or 25 or 30 or 45 =>
                (protesto.Dias, string.Empty),
            TipoProtesto.ProtestarDiasCorridos when protesto.Dias is (>= 6 and <= 29) or 35 or 40 =>
                (6, protesto.Dias.ToString("00", CultureInfo.InvariantCulture)),
            _ => throw new ArgumentException(
                $"Protesto {protesto.Tipo} com {protesto.Dias} dias não tem instrução no CNAB 400 do BB (nota 09).",
                nameof(protesto)),
        };
    }

    /// <summary>
    /// Nota 13 (c): CNPJ — nome em 352-372, espaço, "CNPJ" e o número em
    /// 378-391; CPF — nome em 352-376, espaço, "CPF" e o número em 381-391.
    /// O nome é cortado no tamanho que o manual reserva.
    /// </summary>
    private static string SacadorBb(SacadorAvalista sacador)
    {
        var documento = sacador.Documento;
        var tamanhoNome = documento.EhCnpj ? 21 : 25;
        var nome = sacador.Nome.Length > tamanhoNome ? sacador.Nome[..tamanhoNome] : sacador.Nome.PadRight(tamanhoNome);
        return nome + " " + (documento.EhCnpj ? "CNPJ" : "CPF") + documento.Digitos;
    }

    private static string CodigoCarteiraItau(string carteira) => carteira switch
    {
        "108" or "180" or "121" or "109" or "104" or "188" or "112" or "115" => "I",
        "150" or "147" => "E",
        _ => throw new ArgumentException(
            $"Carteira Itaú '{carteira}' sem código de carteira publicado na NOTA 5 do manual.", nameof(carteira)),
    };

    /// <summary>
    /// Percentual de multa do Bradesco CNAB 400 (66 = "2" considera o
    /// percentual de 67-70). O layout não tem campo de multa em valor; antes
    /// uma multa em reais saía com "2" e 0,00%, ou seja, sem multa. A
    /// BoletoNetCore também só grava percentual nesse layout.
    /// </summary>
    /// <param name="titulo">Título com multa opcional.</param>
    /// <returns>Percentual da multa, ou zero sem multa.</returns>
    /// <exception cref="ArgumentException">Multa em valor fixo.</exception>
    private static decimal MultaPercentualBradesco(Titulo titulo) => titulo.Multa switch
    {
        null => 0m,
        { Tipo: TipoMulta.Percentual } multa => multa.Valor,
        _ => throw new ArgumentException(
            "Bradesco CNAB 400 só aceita multa percentual (posições 66-70); "
                + $"informe a multa do título {titulo.NumeroDocumento} como percentual.",
            nameof(titulo)),
    };

    /// <summary>
    /// Valor em reais por dia exigido pelos campos de mora diária dos
    /// registros CNAB 400 que não têm código de tipo de juros: Itaú 161-173
    /// ("valor de mora por dia de atraso", 9(11)V9(2), nota 12 do manual Itaú
    /// CNAB 400 de janeiro/2017), Bradesco 161-173 e BB 161-173. Conversão em
    /// <see cref="ConversaoJuros.ValorDiarioEmReais"/> (item 2 do plano 2026-12).
    /// </summary>
    /// <param name="titulo">Título com juros opcionais.</param>
    /// <returns>Valor em reais por dia de atraso, ou zero sem juros.</returns>
    internal static decimal JurosDiarioEmReais(Titulo titulo) => ConversaoJuros.ValorDiarioEmReais(titulo);

    private static string novoNumeroSemDv(string nossoNumeroComDv, int tamanho) =>
        novoNumeroDv(nossoNumeroComDv).Length == 0
            ? nossoNumeroComDv
            : nossoNumeroComDv[..^1].PadRight(tamanho, '0');

    private static string novoNumeroDv(string nossoNumeroComDv) =>
        nossoNumeroComDv.Length > 0 && char.IsLetterOrDigit(nossoNumeroComDv[^1])
            ? nossoNumeroComDv[^1..]
            : string.Empty;

    private static string Digito(string? valor) => string.IsNullOrWhiteSpace(valor) ? "0" : valor[..1];

    /// <summary>
    /// Igual a <see cref="Digitos"/>, mas rejeita qualquer caractere não
    /// numérico em vez de descartá-lo. Usado no código da empresa Bradesco:
    /// remover letras silenciosamente enviaria um código diferente do
    /// informado (por exemplo "ABC12" viraria "...0012").
    /// </summary>
    private static string DigitosSemDescarte(string valor, int tamanho, string nome)
    {
        if (valor.Any(c => !char.IsAsciiDigit(c)))
        {
            throw new ArgumentException(
                $"{nome} deve conter apenas dígitos; recebido '{valor}'.", nome);
        }

        if (valor.Length > tamanho)
        {
            throw new ArgumentException($"{nome} excede {tamanho} dígitos.", nome);
        }

        return valor.PadLeft(tamanho, '0');
    }

    private static string Digitos(string valor, int tamanho, string nome)
    {
        var digitos = new string([.. valor.Where(char.IsAsciiDigit)]);
        if (digitos.Length > tamanho)
        {
            throw new ArgumentException($"{nome} excede {tamanho} dígitos.", nome);
        }

        return digitos.PadLeft(tamanho, '0');
    }

    private static string DigitosAlfa(string valor, int tamanho, string nome)
    {
        var resultado = new string([.. valor.Where(char.IsLetterOrDigit)]).ToUpperInvariant();
        if (resultado.Length > tamanho)
        {
            throw new ArgumentException($"{nome} excede {tamanho} posições alfanuméricas.", nome);
        }

        return resultado.PadLeft(tamanho, '0');
    }

    private static string Zeros(int tamanho) => new('0', tamanho);

    private static string DataAnsi(DateOnly data) => data.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

    private static void Validar(Remessa400 remessa)
    {
        if (remessa.NumeroSequencialArquivo is < 0 or > 999999)
        {
            throw new ArgumentOutOfRangeException(nameof(remessa), "Número sequencial do arquivo deve ter até 6 dígitos.");
        }

        if (remessa.Titulos.Count == 0)
        {
            throw new ArgumentException("A remessa CNAB 400 precisa de pelo menos um título.", nameof(remessa));
        }

        // Sequencial do registro (posições 395-400) com 6 dígitos: header +
        // pelo menos um detalhe por título + trailer precisam caber em 999999.
        if (remessa.Titulos.Count + 2L > 999_999)
        {
            throw new ArgumentException(
                $"A remessa teria pelo menos {remessa.Titulos.Count + 2L} registros; o sequencial do registro "
                    + "(posições 395-400) comporta no máximo 999999. Divida os títulos em mais arquivos.",
                nameof(remessa));
        }

        remessa.Cedente.Conta.Validar();

        if (remessa.Banco.Codigo == 237 && remessa.CondicaoEmissaoBradesco is not (1 or 2))
        {
            throw new ArgumentOutOfRangeException(
                nameof(remessa),
                remessa.CondicaoEmissaoBradesco,
                "A condição de emissão do Bradesco deve ser 1 (banco) ou 2 (cliente).");
        }
    }
}
