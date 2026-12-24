using ProcessamentoTransacoes.Api.Dtos;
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
    }
}
