using System.Text.Json;
using ProcessamentoTransacoes.Api.Dtos;
using ProcessamentoTransacoes.Testes.Apoio;

namespace ProcessamentoTransacoes.Testes;

/// <summary>
/// A data do pagamento é sempre gravada e devolvida em UTC, venha como vier no JSON.
/// Os testes leem o JSON de verdade, com as opções que a API usa, porque é a leitura do JSON que decide
/// o que cada formato de data vira.
/// </summary>
public class DataDoPagamentoTestes : TestesDoService
{
    private static readonly JsonSerializerOptions OpcoesDaApi = new(JsonSerializerDefaults.Web);

    private const string CorpoDoPedido = """
        {
          "nsu": "NSU-0001",
          "merchantId": "M003",
          "paymentDate": "DATA",
          "paymentMethod": "debito",
          "brand": "Visa",
          "value": 1180,
          "isAnticipated": false
        }
        """;

    [Theory]
    [InlineData("2026-12-23T10:00:00Z", 10)]      // já em UTC: fica como veio
    [InlineData("2026-12-23T10:00:00-03:00", 13)] // horário de Brasília: em UTC são 3 horas a mais
    [InlineData("2026-12-23T10:00:00+02:00", 8)]  // deslocamento positivo: em UTC são 2 horas a menos
    [InlineData("2026-12-23T10:00:00", 10)]       // sem fuso: tratada como UTC, a hora não muda
    public async Task Data_do_pagamento_e_gravada_em_UTC_em_qualquer_formato(string dataNoJson, int horaEmUtc)
    {
        TransacaoResponse resposta = await ProcessarAsync(LerRequisicao(dataNoJson));

        Assert.Equal(new DateTime(2026, 12, 23, horaEmUtc, 0, 0), resposta.DataDoPagamento);
        Assert.Equal(DateTimeKind.Utc, resposta.DataDoPagamento.Kind);

        DateTime gravada = Assert.Single(Transacoes.Gravadas).DataDoPagamento;
        Assert.Equal(new DateTime(2026, 12, 23, horaEmUtc, 0, 0), gravada);
        Assert.Equal(DateTimeKind.Utc, gravada.Kind);
    }

    [Fact]
    public async Task Datas_da_resposta_saem_no_JSON_com_Z()
    {
        TransacaoResponse resposta = await ProcessarAsync(LerRequisicao("2026-12-23T10:00:00-03:00"));

        using JsonDocument json = JsonDocument.Parse(JsonSerializer.Serialize(resposta, OpcoesDaApi));

        Assert.Equal("2026-12-23T13:00:00Z", json.RootElement.GetProperty("paymentDate").GetString());
        Assert.EndsWith("Z", json.RootElement.GetProperty("processedAt").GetString());
    }

    private static ProcessarTransacaoRequest LerRequisicao(string dataDoPagamento)
    {
        string corpo = CorpoDoPedido.Replace("DATA", dataDoPagamento);

        return JsonSerializer.Deserialize<ProcessarTransacaoRequest>(corpo, OpcoesDaApi)!;
    }
}
