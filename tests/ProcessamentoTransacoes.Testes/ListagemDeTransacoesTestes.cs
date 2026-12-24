using ProcessamentoTransacoes.Api.Dtos;
using ProcessamentoTransacoes.Testes.Apoio;

namespace ProcessamentoTransacoes.Testes;

/// <summary>
/// A listagem (<c>GET /transactions</c>): os filtros de estabelecimento e de NSU são opcionais e podem ser
/// usados juntos.
/// </summary>
public class ListagemDeTransacoesTestes : TestesDoService
{
    [Fact]
    public async Task Sem_filtro_devolve_todas_na_ordem_em_que_foram_gravadas()
    {
        await GravarTresTransacoesAsync();

        List<TransacaoResponse> lista = await ListarAsync(estabelecimento: null, nsu: null);

        Assert.Equal(new[] { "NSU-0001", "NSU-0002", "NSU-0003" }, lista.Select(t => t.Nsu));
    }

    [Fact]
    public async Task So_com_o_estabelecimento_devolve_as_transacoes_dele()
    {
        await GravarTresTransacoesAsync();

        List<TransacaoResponse> lista = await ListarAsync(estabelecimento: "M001", nsu: null);

        Assert.Equal(new[] { "NSU-0001", "NSU-0003" }, lista.Select(t => t.Nsu));
    }

    [Fact]
    public async Task So_com_o_nsu_devolve_a_transacao_dele()
    {
        await GravarTresTransacoesAsync();

        List<TransacaoResponse> lista = await ListarAsync(estabelecimento: null, nsu: "NSU-0002");

        TransacaoResponse transacao = Assert.Single(lista);
        Assert.Equal("NSU-0002", transacao.Nsu);
        Assert.Equal("M003", transacao.CodigoDoEstabelecimento);
        Assert.Equal(1169, transacao.ValorLiquido);
    }

    [Fact]
    public async Task Com_os_dois_filtros_a_transacao_precisa_atender_aos_dois()
    {
        await GravarTresTransacoesAsync();

        List<TransacaoResponse> doEstabelecimento = await ListarAsync(estabelecimento: "M001", nsu: "NSU-0003");
        List<TransacaoResponse> deOutroEstabelecimento = await ListarAsync(estabelecimento: "M003", nsu: "NSU-0003");

        Assert.Equal("NSU-0003", Assert.Single(doEstabelecimento).Nsu);
        Assert.Empty(deOutroEstabelecimento);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Filtro_vazio_ou_so_com_espacos_nao_e_aplicado(string emBranco)
    {
        await GravarTresTransacoesAsync();

        List<TransacaoResponse> lista = await ListarAsync(estabelecimento: emBranco, nsu: emBranco);

        Assert.Equal(3, lista.Count);
    }

    [Fact]
    public async Task Espacos_nas_pontas_dos_filtros_sao_descartados()
    {
        await GravarTresTransacoesAsync();

        List<TransacaoResponse> lista = await ListarAsync(estabelecimento: " M003 ", nsu: " NSU-0002 ");

        Assert.Equal("NSU-0002", Assert.Single(lista).Nsu);
    }

    [Fact]
    public async Task Quando_nada_atende_ao_filtro_devolve_lista_vazia()
    {
        await GravarTresTransacoesAsync();

        Assert.Empty(await ListarAsync(estabelecimento: "M002", nsu: null));
        Assert.Empty(await ListarAsync(estabelecimento: null, nsu: "NSU-9999"));
    }

    private async Task GravarTresTransacoesAsync()
    {
        await ProcessarAsync(Requisicao(nsu: "NSU-0001", estabelecimento: "M001", formaDePagamento: "credito"));
        await ProcessarAsync(Requisicao(nsu: "NSU-0002", estabelecimento: "M003"));
        await ProcessarAsync(Requisicao(nsu: "NSU-0003", estabelecimento: "M001", formaDePagamento: "credito"));
    }

    private Task<List<TransacaoResponse>> ListarAsync(string? estabelecimento, string? nsu)
    {
        return Service.ListarAsync(estabelecimento, nsu, CancellationToken.None);
    }
}
