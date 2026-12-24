using ProcessamentoTransacoes.Api.Entidades;
using ProcessamentoTransacoes.Api.Repositories;

namespace ProcessamentoTransacoes.Testes.Apoio;

/// <summary>
/// Repositório de transações na memória, para testar o Service sem banco.
/// Faz o papel da regra de NSU único do banco: a segunda gravação com o mesmo NSU é recusada.
/// </summary>
public class TransacaoRepositoryFalso : ITransacaoRepository
{
    private readonly List<TransacaoProcessada> _gravadas = new();

    /// <summary>Transações gravadas, na ordem em que entraram.</summary>
    public IReadOnlyList<TransacaoProcessada> Gravadas => _gravadas;

    /// <summary>
    /// Quando verdadeiro, a consulta de NSU não enxerga o que já foi gravado. Imita dois pedidos com o mesmo
    /// NSU chegando juntos: os dois passam pela consulta e só a gravação do segundo é recusada.
    /// </summary>
    public bool ConsultaNaoEnxergaOQueFoiGravado { get; set; }

    public Task<bool> ExisteNsuAsync(string nsu, CancellationToken cancelamento)
    {
        bool existe = !ConsultaNaoEnxergaOQueFoiGravado && _gravadas.Any(t => Iguais(t.Nsu, nsu));

        return Task.FromResult(existe);
    }

    public Task<bool> TentarAdicionarAsync(TransacaoProcessada transacao, CancellationToken cancelamento)
    {
        if (_gravadas.Any(t => Iguais(t.Nsu, transacao.Nsu)))
        {
            return Task.FromResult(false);
        }

        // No banco, o Id é gerado na gravação.
        transacao.Id = _gravadas.Count + 1;
        _gravadas.Add(transacao);

        return Task.FromResult(true);
    }

    public Task<List<TransacaoProcessada>> ListarAsync(
        string? codigoDoEstabelecimento, string? nsu, CancellationToken cancelamento)
    {
        // Como no repositório de verdade: filtro nulo não é aplicado; qualquer outro valor é comparado.
        List<TransacaoProcessada> encontradas = _gravadas
            .Where(t => codigoDoEstabelecimento is null || Iguais(t.CodigoDoEstabelecimento, codigoDoEstabelecimento))
            .Where(t => nsu is null || Iguais(t.Nsu, nsu))
            .ToList();

        return Task.FromResult(encontradas);
    }

    private static bool Iguais(string a, string b)
    {
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
