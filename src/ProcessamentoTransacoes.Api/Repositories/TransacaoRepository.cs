using Microsoft.EntityFrameworkCore;
using ProcessamentoTransacoes.Api.Dados;

namespace ProcessamentoTransacoes.Api.Repositories;

public class TransacaoRepository : ITransacaoRepository
{
    private readonly TransacoesDbContext _contexto;

    public TransacaoRepository(TransacoesDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<bool> ExisteNsuAsync(string nsu, CancellationToken cancelamento)
    {
        return await _contexto.TransacoesProcessadas.AnyAsync(t => t.Nsu == nsu, cancelamento);
    }
}
