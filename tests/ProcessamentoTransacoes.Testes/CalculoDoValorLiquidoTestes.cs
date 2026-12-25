using ProcessamentoTransacoes.Api.Dtos;
using ProcessamentoTransacoes.Api.Entidades;
using ProcessamentoTransacoes.Testes.Apoio;

namespace ProcessamentoTransacoes.Testes;

/// <summary>
/// A regra central do enunciado: valor líquido = valor - valor * (taxa + taxa de antecipação),
/// arredondado para cima uma única vez, sobre o resultado final.
/// </summary>
public class CalculoDoValorLiquidoTestes : TestesDoService
{
    [Fact]
    public async Task Exemplo_do_enunciado_1180_no_debito_Visa_do_M003_da_1169()
    {
        // 1180 - (1180 * 0,0100) = 1168,20, que sobe para 1169.
        TransacaoResponse resposta = await ProcessarAsync(
            Requisicao(estabelecimento: "M003", formaDePagamento: "debito", bandeira: "Visa", valor: 1180));

        Assert.Equal(1169, resposta.ValorLiquido);
        Assert.Equal(1180, resposta.ValorOriginal);
    }

    [Fact]
    public async Task Com_antecipacao_a_taxa_do_estabelecimento_e_somada_e_da_1157()
    {
        // Taxa de 1% mais 1% de antecipação do M003: 1180 - (1180 * 0,0200) = 1156,40, que sobe para 1157.
        TransacaoResponse resposta = await ProcessarAsync(Requisicao(valor: 1180, antecipada: true));

        Assert.Equal(1157, resposta.ValorLiquido);
        Assert.True(resposta.Antecipada);
    }

    // As dez combinações com taxa do seed, com e sem antecipação, para 1180 centavos.
    [Theory]
    [InlineData("M001", "credito", "Visa", false, 1153)]       // 2,30%: 1152,86
    [InlineData("M001", "credito", "Visa", true, 1136)]        // 2,30% + 1,50%: 1135,16
    [InlineData("M001", "credito", "Mastercard", false, 1152)] // 2,40%: 1151,68
    [InlineData("M001", "credito", "Mastercard", true, 1134)]  // 2,40% + 1,50%: 1133,98
    [InlineData("M001", "credito", "Elo", false, 1150)]        // 2,60%: 1149,32
    [InlineData("M001", "credito", "Elo", true, 1132)]         // 2,60% + 1,50%: 1131,62
    [InlineData("M002", "credito", "Visa", false, 1156)]       // 2,10%: 1155,22
    [InlineData("M002", "credito", "Visa", true, 1132)]        // 2,10% + 2,00%: 1131,62
    [InlineData("M002", "credito", "Mastercard", false, 1155)] // 2,20%: 1154,04
    [InlineData("M002", "credito", "Mastercard", true, 1131)]  // 2,20% + 2,00%: 1130,44
    [InlineData("M002", "debito", "Visa", false, 1168)]        // 1,10%: 1167,02
    [InlineData("M002", "debito", "Visa", true, 1144)]         // 1,10% + 2,00%: 1143,42
    [InlineData("M002", "debito", "Mastercard", false, 1166)]  // 1,20%: 1165,84
    [InlineData("M002", "debito", "Mastercard", true, 1143)]   // 1,20% + 2,00%: 1142,24
    [InlineData("M003", "credito", "Visa", false, 1157)]       // 2,00%: 1156,40
    [InlineData("M003", "credito", "Visa", true, 1145)]        // 2,00% + 1,00%: 1144,60
    [InlineData("M003", "debito", "Visa", false, 1169)]        // 1,00%: 1168,20
    [InlineData("M003", "debito", "Visa", true, 1157)]         // 1,00% + 1,00%: 1156,40
    [InlineData("M003", "debito", "Elo", false, 1165)]         // 1,30%: 1164,66
    [InlineData("M003", "debito", "Elo", true, 1153)]          // 1,30% + 1,00%: 1152,86
    public async Task Cada_combinacao_com_taxa_do_seed_da_o_valor_liquido_esperado(
        string estabelecimento, string formaDePagamento, string bandeira, bool antecipada, int esperado)
    {
        TransacaoResponse resposta = await ProcessarAsync(Requisicao(
            estabelecimento: estabelecimento,
            formaDePagamento: formaDePagamento,
            bandeira: bandeira,
            valor: 1180,
            antecipada: antecipada));

        Assert.Equal(esperado, resposta.ValorLiquido);
    }

    // O arredondamento é sempre para cima, e só acontece quando sobra fração.
    [Theory]
    [InlineData("M001", "credito", "Visa", 10000, false, 9770)] // 9770,00 exato: não sobe
    [InlineData("M003", "debito", "Visa", 10000, true, 9800)]   // 9800,00 exato, com antecipação: não sobe
    [InlineData("M003", "debito", "Visa", 100, false, 99)]      // 99,00 exato: não sobe
    [InlineData("M001", "credito", "Visa", 913, false, 893)]    // 892,001: a menor fração já sobe
    [InlineData("M003", "debito", "Elo", 923, false, 912)]      // 911,001
    [InlineData("M001", "credito", "Visa", 87, false, 85)]      // 84,999: sobe só até o inteiro seguinte
    [InlineData("M003", "debito", "Visa", 1, false, 1)]         // 0,99: um centavo continua um centavo
    public async Task Resultado_exato_nao_muda_e_qualquer_fracao_sobe_para_o_centavo_seguinte(
        string estabelecimento, string formaDePagamento, string bandeira, int valor, bool antecipada, int esperado)
    {
        TransacaoResponse resposta = await ProcessarAsync(Requisicao(
            estabelecimento: estabelecimento,
            formaDePagamento: formaDePagamento,
            bandeira: bandeira,
            valor: valor,
            antecipada: antecipada));

        Assert.Equal(esperado, resposta.ValorLiquido);
    }

    // A conta é feita em decimal: o maior valor que cabe no campo value não estoura nem perde precisão.
    [Theory]
    [InlineData("M001", "credito", "Visa", 2098091524)] // 2.098.091.523,119
    [InlineData("M003", "debito", "Visa", 2126008811)]  // 2.126.008.810,53
    public async Task Maior_valor_possivel_e_calculado_sem_estouro(
        string estabelecimento, string formaDePagamento, string bandeira, int esperado)
    {
        TransacaoResponse resposta = await ProcessarAsync(Requisicao(
            estabelecimento: estabelecimento,
            formaDePagamento: formaDePagamento,
            bandeira: bandeira,
            valor: int.MaxValue));

        Assert.Equal(esperado, resposta.ValorLiquido);
    }

    // As oito combinações sem taxa cadastrada no seed. O valor líquido é 0 e a transação é gravada assim mesmo.
    [Theory]
    [InlineData("M001", "debito", "Visa", false)] // caso de teste do enunciado
    [InlineData("M001", "debito", "Visa", true)]  // com antecipação o resultado é o mesmo
    [InlineData("M001", "debito", "Mastercard", false)]
    [InlineData("M001", "debito", "Elo", true)]
    [InlineData("M002", "credito", "Elo", false)]
    [InlineData("M002", "debito", "Elo", true)]
    [InlineData("M003", "credito", "Mastercard", false)]
    [InlineData("M003", "credito", "Elo", true)]
    [InlineData("M003", "debito", "Mastercard", true)]
    public async Task Sem_taxa_cadastrada_o_valor_liquido_e_zero_e_a_transacao_e_gravada(
        string estabelecimento, string formaDePagamento, string bandeira, bool antecipada)
    {
        TransacaoResponse resposta = await ProcessarAsync(Requisicao(
            estabelecimento: estabelecimento,
            formaDePagamento: formaDePagamento,
            bandeira: bandeira,
            valor: 1180,
            antecipada: antecipada));

        Assert.Equal(0, resposta.ValorLiquido);
        Assert.Equal(1180, resposta.ValorOriginal);

        TransacaoProcessada gravada = Assert.Single(Transacoes.Gravadas);
        Assert.Equal(0, gravada.ValorLiquido);
    }

    [Fact]
    public async Task Taxa_zero_cadastrada_nao_e_o_mesmo_que_sem_taxa()
    {
        // Não existe no seed. "Taxa 0" segue a fórmula; só a falta de taxa zera o valor líquido.
        Estabelecimentos.AdicionarEstabelecimento("T001", taxaDeAntecipacao: 0.0100m);
        Estabelecimentos.AdicionarTaxa("T001", "credito", "Visa", 0m);

        TransacaoResponse semAntecipacao = await ProcessarAsync(Requisicao(
            nsu: "NSU-0001", estabelecimento: "T001", formaDePagamento: "credito", antecipada: false));
        TransacaoResponse comAntecipacao = await ProcessarAsync(Requisicao(
            nsu: "NSU-0002", estabelecimento: "T001", formaDePagamento: "credito", antecipada: true));

        Assert.Equal(1180, semAntecipacao.ValorLiquido); // nada a descontar
        Assert.Equal(1169, comAntecipacao.ValorLiquido); // só o 1% da antecipação: 1168,20
    }

    [Fact]
    public async Task Taxas_que_somam_100_por_cento_zeram_o_valor_liquido()
    {
        Estabelecimentos.AdicionarEstabelecimento("T002", taxaDeAntecipacao: 0.1000m);
        Estabelecimentos.AdicionarTaxa("T002", "credito", "Visa", 0.9000m);

        TransacaoResponse resposta = await ProcessarAsync(Requisicao(
            estabelecimento: "T002", formaDePagamento: "credito", valor: 1180, antecipada: true));

        Assert.Equal(0, resposta.ValorLiquido);
    }

    [Fact]
    public async Task Taxas_acima_de_100_por_cento_dao_valor_liquido_negativo()
    {
        // O enunciado não define um piso, então a fórmula é aplicada como está.
        // Quem não deveria deixar as taxas passarem de 100% é o cadastro.
        Estabelecimentos.AdicionarEstabelecimento("T003", taxaDeAntecipacao: 0.1000m);
        Estabelecimentos.AdicionarTaxa("T003", "credito", "Visa", 0.9500m);

        TransacaoResponse resposta = await ProcessarAsync(Requisicao(
            estabelecimento: "T003", formaDePagamento: "credito", valor: 1181, antecipada: true));

        // 1181 - (1181 * 1,05) = -59,05, e o arredondamento para cima de -59,05 é -59.
        Assert.Equal(-59, resposta.ValorLiquido);
    }

    [Fact]
    public async Task Conta_em_decimal_e_exata_onde_o_double_erraria()
    {
        // 35% de taxa mais 4% de antecipação sobre 100 centavos: o valor líquido exato é 61.
        // Em double, 0,35 + 0,04 não dá exatamente 0,39. A conta sairia 61,00000000000001 e o arredondamento
        // para cima levaria a 62. Com as taxas pequenas do seed o double acerta; o decimal acerta sempre.
        Estabelecimentos.AdicionarEstabelecimento("T004", taxaDeAntecipacao: 0.0400m);
        Estabelecimentos.AdicionarTaxa("T004", "credito", "Visa", 0.3500m);

        TransacaoResponse resposta = await ProcessarAsync(Requisicao(
            estabelecimento: "T004", formaDePagamento: "credito", valor: 100, antecipada: true));

        Assert.Equal(61, resposta.ValorLiquido);
    }
}
