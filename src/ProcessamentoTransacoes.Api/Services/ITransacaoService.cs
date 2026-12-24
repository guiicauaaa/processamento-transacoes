using ProcessamentoTransacoes.Api.Dtos;
using ProcessamentoTransacoes.Api.Excecoes;

namespace ProcessamentoTransacoes.Api.Services;

/// <summary>
/// Regras de negócio das transações. É a única camada com quem o Controller conversa.
/// </summary>
public interface ITransacaoService
{
    /// <summary>
    /// Processa uma transação: calcula o valor líquido, grava e devolve o que foi gravado.
    /// Espera a requisição já validada na entrada da API (campos obrigatórios, tamanhos e valor maior que zero).
    /// </summary>
    /// <exception cref="DadosInvalidosException">Forma de pagamento ou bandeira fora da lista aceita.</exception>
    /// <exception cref="NsuDuplicadoException">Já existe uma transação com o mesmo NSU.</exception>
    /// <exception cref="EstabelecimentoNaoEncontradoException">O estabelecimento não está cadastrado.</exception>
    Task<TransacaoResponse> ProcessarAsync(ProcessarTransacaoRequest requisicao, CancellationToken cancelamento);

    /// <summary>
    /// Lista as transações processadas, na ordem em que foram gravadas. Os dois filtros são opcionais:
    /// filtro nulo, vazio ou só com espaços não é aplicado.
    /// </summary>
    Task<List<TransacaoResponse>> ListarAsync(
        string? codigoDoEstabelecimento, string? nsu, CancellationToken cancelamento);
}
