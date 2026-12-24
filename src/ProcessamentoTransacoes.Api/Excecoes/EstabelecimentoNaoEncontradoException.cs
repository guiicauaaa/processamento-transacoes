namespace ProcessamentoTransacoes.Api.Excecoes;

/// <summary>
/// Lançada pelo Service quando o estabelecimento informado não está cadastrado. Na API vira 404 (Not Found).
/// </summary>
public class EstabelecimentoNaoEncontradoException : Exception
{
    public EstabelecimentoNaoEncontradoException(string codigo)
        : base($"Estabelecimento '{codigo}' não encontrado.")
    {
    }
}
