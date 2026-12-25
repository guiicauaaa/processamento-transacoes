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

    [Fact]
    public async Task Nsu_repetido_e_recusado_e_o_registro_original_fica_intacto()
    {
        await ProcessarAsync(Requisicao(nsu: "NSU-0001", estabelecimento: "M003", valor: 1180));

        // Segundo pedido com o mesmo NSU e todo o resto diferente.
        NsuDuplicadoException erro = await Assert.ThrowsAsync<NsuDuplicadoException>(() => ProcessarAsync(
            Requisicao(nsu: "NSU-0001", estabelecimento: "M001", formaDePagamento: "credito", valor: 5000)));

        Assert.Contains("NSU-0001", erro.Message);

        TransacaoProcessada gravada = Assert.Single(Transacoes.Gravadas);
        Assert.Equal("M003", gravada.CodigoDoEstabelecimento);
        Assert.Equal("debito", gravada.FormaDePagamento);
        Assert.Equal(1180, gravada.ValorOriginal);
        Assert.Equal(1169, gravada.ValorLiquido);
    }

    [Fact]
    public async Task Nsu_repetido_em_pedidos_simultaneos_e_recusado_na_gravacao()
    {
        // Os dois pedidos passam pela consulta de NSU. Quem segura o segundo é a regra de NSU único do banco,
        // e o Service responde do mesmo jeito: NSU duplicado.
        Transacoes.ConsultaNaoEnxergaOQueFoiGravado = true;
        await ProcessarAsync(Requisicao(nsu: "NSU-0001", valor: 1180));

        await Assert.ThrowsAsync<NsuDuplicadoException>(() => ProcessarAsync(
            Requisicao(nsu: "NSU-0001", valor: 5000)));

        TransacaoProcessada gravada = Assert.Single(Transacoes.Gravadas);
        Assert.Equal(1180, gravada.ValorOriginal);
    }

    [Fact]
    public async Task Estabelecimento_nao_cadastrado_e_recusado_e_nada_e_gravado()
    {
        EstabelecimentoNaoEncontradoException erro =
            await Assert.ThrowsAsync<EstabelecimentoNaoEncontradoException>(() => ProcessarAsync(
                Requisicao(estabelecimento: "M999")));

        Assert.Contains("M999", erro.Message);
        Assert.Empty(Transacoes.Gravadas);
    }

    [Theory]
    [InlineData("pix")]
    [InlineData("credit")]
    [InlineData("crédito")] // com acento não é o valor do enunciado
    public async Task Forma_de_pagamento_fora_da_lista_e_recusada_com_os_valores_aceitos_na_mensagem(
        string formaDePagamento)
    {
        DadosInvalidosException erro = await Assert.ThrowsAsync<DadosInvalidosException>(() => ProcessarAsync(
            Requisicao(formaDePagamento: formaDePagamento)));

        Assert.Equal("paymentMethod", erro.Campo);
        Assert.Equal("O campo paymentMethod deve ser um destes valores: credito, debito.", erro.Message);
        Assert.Empty(Transacoes.Gravadas);
    }

    [Theory]
    [InlineData("Amex")]
    [InlineData("Hipercard")]
    [InlineData("Visa Electron")]
    public async Task Bandeira_fora_da_lista_e_recusada_com_os_valores_aceitos_na_mensagem(string bandeira)
    {
        DadosInvalidosException erro = await Assert.ThrowsAsync<DadosInvalidosException>(() => ProcessarAsync(
            Requisicao(bandeira: bandeira)));

        Assert.Equal("brand", erro.Campo);
        Assert.Equal("O campo brand deve ser um destes valores: Visa, Mastercard, Elo.", erro.Message);
        Assert.Empty(Transacoes.Gravadas);
    }

    [Theory]
    [InlineData("CREDITO", "VISA", "credito", "Visa")]
    [InlineData("Debito", "elo", "debito", "Elo")]
    [InlineData(" debito ", " mastercard ", "debito", "Mastercard")]
    public async Task Forma_de_pagamento_e_bandeira_valem_em_qualquer_caixa_e_sao_gravadas_na_grafia_do_cadastro(
        string formaInformada, string bandeiraInformada, string formaGravada, string bandeiraGravada)
    {
        TransacaoResponse resposta = await ProcessarAsync(Requisicao(
            formaDePagamento: formaInformada, bandeira: bandeiraInformada));

        Assert.Equal(formaGravada, resposta.FormaDePagamento);
        Assert.Equal(bandeiraGravada, resposta.Bandeira);

        TransacaoProcessada gravada = Assert.Single(Transacoes.Gravadas);
        Assert.Equal(formaGravada, gravada.FormaDePagamento);
        Assert.Equal(bandeiraGravada, gravada.Bandeira);
    }

    [Fact]
    public async Task Espacos_nas_pontas_dos_textos_sao_descartados()
    {
        TransacaoResponse resposta = await ProcessarAsync(Requisicao(
            nsu: "  NSU-0001  ", estabelecimento: " M003 ", formaDePagamento: " debito ", bandeira: " Visa "));

        Assert.Equal("NSU-0001", resposta.Nsu);
        Assert.Equal("M003", resposta.CodigoDoEstabelecimento);
        Assert.Equal(1169, resposta.ValorLiquido);
    }

    [Fact]
    public async Task Codigo_do_estabelecimento_e_gravado_como_esta_no_cadastro()
    {
        // O banco não diferencia maiúsculas de minúsculas, então "m003" encontra o M003.
        // O que vai para a transação é a grafia do cadastro.
        TransacaoResponse resposta = await ProcessarAsync(Requisicao(estabelecimento: "m003"));

        Assert.Equal("M003", resposta.CodigoDoEstabelecimento);
        Assert.Equal(1169, resposta.ValorLiquido);
    }

    [Fact]
    public async Task Com_mais_de_um_problema_vale_a_ordem_dado_invalido_nsu_repetido_estabelecimento()
    {
        await ProcessarAsync(Requisicao(nsu: "NSU-0001"));

        // NSU repetido, estabelecimento que não existe e bandeira fora da lista: o dado inválido vem primeiro.
        await Assert.ThrowsAsync<DadosInvalidosException>(() => ProcessarAsync(
            Requisicao(nsu: "NSU-0001", estabelecimento: "M999", bandeira: "Amex")));

        // NSU repetido e estabelecimento que não existe: o NSU repetido vem primeiro.
        await Assert.ThrowsAsync<NsuDuplicadoException>(() => ProcessarAsync(
            Requisicao(nsu: "NSU-0001", estabelecimento: "M999")));

        Assert.Single(Transacoes.Gravadas);
    }
}
