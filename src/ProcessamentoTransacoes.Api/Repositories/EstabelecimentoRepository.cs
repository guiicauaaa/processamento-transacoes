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

    public async Task<decimal?> ObterTaxaAsync(
        string codigoDoEstabelecimento, string formaDePagamento, string bandeira, CancellationToken cancelamento)
    {
        // O (decimal?) faz a consulta devolver nulo quando não existe a linha. Sem ele viria 0,
        // e "sem taxa cadastrada" seria confundido com "taxa zero".
        return await _contexto.TaxasDosEstabelecimentos
            .Where(t => t.CodigoDoEstabelecimento == codigoDoEstabelecimento
                && t.FormaDePagamento == formaDePagamento
                && t.Bandeira == bandeira)
            .Select(t => (decimal?)t.Taxa)
            .FirstOrDefaultAsync(cancelamento);
    }
}
