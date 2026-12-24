using System.Text.Json;
using ProcessamentoTransacoes.Api.Dtos;

namespace ProcessamentoTransacoes.Testes;

/// <summary>
/// O código tem nomes em português e o JSON segue os nomes do enunciado, em inglês. Estes testes protegem
/// essa tradução: um nome errado em um <c>[JsonPropertyName]</c> quebra aqui, sem precisar subir a API.
/// </summary>
public class ContratoJsonTestes
{
    private static readonly JsonSerializerOptions OpcoesDaApi = new(JsonSerializerDefaults.Web);

    [Fact]
    public void Requisicao_e_lida_pelos_sete_nomes_de_campo_do_enunciado()
    {
        const string corpo = """
            {
              "nsu": "NSU-0001",
              "merchantId": "M003",
              "paymentDate": "2026-12-23T10:00:00Z",
              "paymentMethod": "debito",
              "brand": "Visa",
              "value": 1180,
              "isAnticipated": true
            }
            """;

        ProcessarTransacaoRequest? requisicao =
            JsonSerializer.Deserialize<ProcessarTransacaoRequest>(corpo, OpcoesDaApi);

        Assert.NotNull(requisicao);
        Assert.Equal("NSU-0001", requisicao.Nsu);
        Assert.Equal("M003", requisicao.CodigoDoEstabelecimento);
        Assert.Equal(new DateTime(2026, 12, 23, 10, 0, 0), requisicao.DataDoPagamento);
        Assert.Equal("debito", requisicao.FormaDePagamento);
        Assert.Equal("Visa", requisicao.Bandeira);
        Assert.Equal(1180, requisicao.Valor);
        Assert.True(requisicao.Antecipada);
    }

    [Fact]
    public void Resposta_tem_os_dez_campos_do_enunciado_na_mesma_ordem()
    {
        using JsonDocument json = JsonDocument.Parse(JsonSerializer.Serialize(RespostaDeExemplo(), OpcoesDaApi));

        string[] camposDoEnunciado =
        {
            "id", "nsu", "merchantId", "paymentDate", "paymentMethod", "brand",
            "originalValue", "netValue", "isAnticipated", "processedAt",
        };

        Assert.Equal(camposDoEnunciado, json.RootElement.EnumerateObject().Select(campo => campo.Name));
    }

    [Fact]
    public void Cada_campo_da_resposta_leva_o_valor_certo()
    {
        using JsonDocument json = JsonDocument.Parse(JsonSerializer.Serialize(RespostaDeExemplo(), OpcoesDaApi));
        JsonElement raiz = json.RootElement;

        Assert.Equal(7, raiz.GetProperty("id").GetInt32());
        Assert.Equal("NSU-0001", raiz.GetProperty("nsu").GetString());
        Assert.Equal("M003", raiz.GetProperty("merchantId").GetString());
        Assert.Equal("2026-12-23T10:00:00Z", raiz.GetProperty("paymentDate").GetString());
        Assert.Equal("debito", raiz.GetProperty("paymentMethod").GetString());
        Assert.Equal("Visa", raiz.GetProperty("brand").GetString());
        Assert.Equal(1180, raiz.GetProperty("originalValue").GetInt32());
        Assert.Equal(1157, raiz.GetProperty("netValue").GetInt32());
        Assert.True(raiz.GetProperty("isAnticipated").GetBoolean());
        Assert.Equal("2026-12-24T15:30:00Z", raiz.GetProperty("processedAt").GetString());
    }

    private static TransacaoResponse RespostaDeExemplo()
    {
        return new TransacaoResponse
        {
            Id = 7,
            Nsu = "NSU-0001",
            CodigoDoEstabelecimento = "M003",
            DataDoPagamento = new DateTime(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc),
            FormaDePagamento = "debito",
            Bandeira = "Visa",
            ValorOriginal = 1180,
            ValorLiquido = 1157,
            Antecipada = true,
            ProcessadaEm = new DateTime(2026, 12, 24, 15, 30, 0, DateTimeKind.Utc),
        };
    }
}
