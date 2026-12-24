namespace ProcessamentoTransacoes.Api.Excecoes;

/// <summary>
/// Lançada pelo Service quando um campo da requisição tem um valor que a regra de negócio não aceita,
/// como uma bandeira fora da lista. Na API vira 400 (Bad Request).
/// </summary>
public class DadosInvalidosException : Exception
{
    public DadosInvalidosException(string campo, string mensagem)
        : base(mensagem)
    {
        Campo = campo;
    }

    /// <summary>Nome do campo no JSON da requisição, como <c>paymentMethod</c>.</summary>
    public string Campo { get; }
}
