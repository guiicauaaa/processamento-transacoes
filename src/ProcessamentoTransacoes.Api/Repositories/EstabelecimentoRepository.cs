using Microsoft.EntityFrameworkCore;
using ProcessamentoTransacoes.Api.Dados;
using ProcessamentoTransacoes.Api.Entidades;

namespace ProcessamentoTransacoes.Api.Repositories;

public class EstabelecimentoRepository : IEstabelecimentoRepository
{
    private readonly TransacoesDbContext _contexto;

    public EstabelecimentoRepository(TransacoesDbContext contexto)
    {
        _contexto = contexto;
    }

    public async Task<Estabelecimento?> ObterPorCodigoAsync(string codigo, CancellationToken cancelamento)
    {
        // AsNoTracking: a API só lê os estabelecimentos, então o EF não precisa acompanhar alterações neles.
        return await _contexto.Estabelecimentos
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Codigo == codigo, cancelamento);
    }
}
