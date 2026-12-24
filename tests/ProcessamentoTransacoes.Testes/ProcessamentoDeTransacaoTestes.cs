using ProcessamentoTransacoes.Api.Dtos;
using ProcessamentoTransacoes.Api.Entidades;
using ProcessamentoTransacoes.Api.Excecoes;
using ProcessamentoTransacoes.Testes.Apoio;

namespace ProcessamentoTransacoes.Testes;

/// <summary>
/// O caminho do processamento: o que é gravado e devolvido, e as recusas (NSU repetido, estabelecimento
/// não cadastrado, forma de pagamento ou bandeira fora da lista).
/// </summary>
public class ProcessamentoDeTransacaoTestes : TestesDoService
{
    [Fact]
    public async Task Transacao_valida_e_gravada_e_devolvida_com_os_dados_do_pedido()
    {
        DateTime antes = DateTime.UtcNow;

        TransacaoResponse resposta = await ProcessarAsync(Requisicao(
            nsu: "NSU-0001", estabelecimento: "M003", formaDePagamento: "debito", bandeira: "Visa", valor: 1180));

        DateTime depois = DateTime.UtcNow;

        Assert.Equal(1, resposta.Id);
        Assert.Equal("NSU-0001", resposta.Nsu);
        Assert.Equal("M003", resposta.CodigoDoEstabelecimento);
        Assert.Equal(new DateTime(2026, 12, 23, 10, 0, 0), resposta.DataDoPagamento);
        Assert.Equal("debito", resposta.FormaDePagamento);
        Assert.Equal("Visa", resposta.Bandeira);
        Assert.Equal(1180, resposta.ValorOriginal);
        Assert.Equal(1169, resposta.ValorLiquido);
        Assert.False(resposta.Antecipada);

        // processedAt é o momento do processamento, em UTC.
        Assert.InRange(resposta.ProcessadaEm, antes, depois);
        Assert.Equal(DateTimeKind.Utc, resposta.ProcessadaEm.Kind);

        // O que foi devolvido é o que foi gravado.
        TransacaoProcessada gravada = Assert.Single(Transacoes.Gravadas);
        Assert.Equal(resposta.Id, gravada.Id);
        Assert.Equal(resposta.Nsu, gravada.Nsu);
        Assert.Equal(resposta.CodigoDoEstabelecimento, gravada.CodigoDoEstabelecimento);
        Assert.Equal(resposta.DataDoPagamento, gravada.DataDoPagamento);
        Assert.Equal(resposta.FormaDePagamento, gravada.FormaDePagamento);
        Assert.Equal(resposta.Bandeira, gravada.Bandeira);
        Assert.Equal(resposta.ValorOriginal, gravada.ValorOriginal);
        Assert.Equal(resposta.ValorLiquido, gravada.ValorLiquido);
        Assert.Equal(resposta.Antecipada, gravada.Antecipada);
        Assert.Equal(resposta.ProcessadaEm, gravada.ProcessadaEm);
    }
}
