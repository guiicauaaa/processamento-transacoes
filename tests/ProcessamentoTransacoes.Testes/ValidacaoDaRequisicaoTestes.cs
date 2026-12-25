using System.ComponentModel.DataAnnotations;
using ProcessamentoTransacoes.Api.Dtos;

namespace ProcessamentoTransacoes.Testes;

/// <summary>
/// As validações declaradas no DTO da requisição. Na API quem as aplica é o ASP.NET Core, antes de chamar
/// o Controller; aqui elas são conferidas direto, sem subir a API.
/// </summary>
public class ValidacaoDaRequisicaoTestes
{
    [Fact]
    public void Requisicao_completa_nao_tem_erro()
    {
        Assert.Empty(Validar(RequisicaoValida()));
    }

    [Fact]
    public void Requisicao_vazia_acusa_os_sete_campos_obrigatorios()
    {
        List<string> erros = Validar(new ProcessarTransacaoRequest());

        Assert.Equal(7, erros.Count);
        Assert.Contains("O campo nsu é obrigatório.", erros);
        Assert.Contains("O campo merchantId é obrigatório.", erros);
        Assert.Contains("O campo paymentDate é obrigatório.", erros);
        Assert.Contains("O campo paymentMethod é obrigatório.", erros);
        Assert.Contains("O campo brand é obrigatório.", erros);
        Assert.Contains("O campo value é obrigatório.", erros);
        Assert.Contains("O campo isAnticipated é obrigatório.", erros);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Texto_vazio_ou_so_com_espacos_conta_como_campo_que_nao_veio(string emBranco)
    {
        ProcessarTransacaoRequest requisicao = RequisicaoValida();
        requisicao.Nsu = emBranco;
        requisicao.CodigoDoEstabelecimento = emBranco;
        requisicao.FormaDePagamento = emBranco;
        requisicao.Bandeira = emBranco;

        List<string> erros = Validar(requisicao);

        Assert.Equal(4, erros.Count);
        Assert.Contains("O campo nsu é obrigatório.", erros);
        Assert.Contains("O campo merchantId é obrigatório.", erros);
        Assert.Contains("O campo paymentMethod é obrigatório.", erros);
        Assert.Contains("O campo brand é obrigatório.", erros);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-1180)]
    public void Valor_zero_ou_negativo_e_recusado(int valor)
    {
        ProcessarTransacaoRequest requisicao = RequisicaoValida();
        requisicao.Valor = valor;

        string erro = Assert.Single(Validar(requisicao));
        Assert.Equal("O campo value deve ser um inteiro maior que zero (centavos).", erro);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(int.MaxValue)]
    public void Valor_de_um_centavo_ate_o_maior_inteiro_e_aceito(int valor)
    {
        ProcessarTransacaoRequest requisicao = RequisicaoValida();
        requisicao.Valor = valor;

        Assert.Empty(Validar(requisicao));
    }

    [Fact]
    public void Textos_aceitam_ate_o_tamanho_da_coluna_do_banco()
    {
        ProcessarTransacaoRequest requisicao = RequisicaoValida();
        requisicao.Nsu = new string('N', 50);
        requisicao.CodigoDoEstabelecimento = new string('M', 50);
        requisicao.FormaDePagamento = new string('F', 20); // a lista de valores aceitos é conferida no Service
        requisicao.Bandeira = new string('B', 20);

        Assert.Empty(Validar(requisicao));
    }

    [Fact]
    public void Textos_com_um_caractere_a_mais_que_a_coluna_do_banco_sao_recusados()
    {
        ProcessarTransacaoRequest requisicao = RequisicaoValida();
        requisicao.Nsu = new string('N', 51);
        requisicao.CodigoDoEstabelecimento = new string('M', 51);
        requisicao.FormaDePagamento = new string('F', 21);
        requisicao.Bandeira = new string('B', 21);

        List<string> erros = Validar(requisicao);

        Assert.Equal(4, erros.Count);
        Assert.Contains("O campo nsu deve ter no máximo 50 caracteres.", erros);
        Assert.Contains("O campo merchantId deve ter no máximo 50 caracteres.", erros);
        Assert.Contains("O campo paymentMethod deve ter no máximo 20 caracteres.", erros);
        Assert.Contains("O campo brand deve ter no máximo 20 caracteres.", erros);
    }

    private static ProcessarTransacaoRequest RequisicaoValida()
    {
        return new ProcessarTransacaoRequest
        {
            Nsu = "NSU-0001",
            CodigoDoEstabelecimento = "M003",
            DataDoPagamento = new DateTime(2026, 12, 23, 10, 0, 0, DateTimeKind.Utc),
            FormaDePagamento = "debito",
            Bandeira = "Visa",
            Valor = 1180,
            Antecipada = false,
        };
    }

    // Aplica as mesmas anotações ([Required], [StringLength], [Range]) que o ASP.NET Core aplica na API.
    private static List<string> Validar(ProcessarTransacaoRequest requisicao)
    {
        var resultados = new List<ValidationResult>();
        Validator.TryValidateObject(
            requisicao, new ValidationContext(requisicao), resultados, validateAllProperties: true);

        return resultados.Select(resultado => resultado.ErrorMessage ?? string.Empty).ToList();
    }
}
