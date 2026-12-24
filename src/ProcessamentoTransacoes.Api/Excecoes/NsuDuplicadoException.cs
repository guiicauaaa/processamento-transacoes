namespace ProcessamentoTransacoes.Api.Excecoes;

/// <summary>
/// Lançada pelo Service quando o NSU informado já foi processado. Na API vira 409 (Conflict).
/// </summary>
public class NsuDuplicadoException : Exception
{
    public NsuDuplicadoException(string nsu)
        : base($"Já existe uma transação processada com o NSU '{nsu}'.")
    {
    }
}
