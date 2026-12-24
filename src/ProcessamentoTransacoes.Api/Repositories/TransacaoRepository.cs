using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ProcessamentoTransacoes.Api.Dados;
using ProcessamentoTransacoes.Api.Entidades;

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

    public async Task<bool> TentarAdicionarAsync(TransacaoProcessada transacao, CancellationToken cancelamento)
    {
        _contexto.TransacoesProcessadas.Add(transacao);

        try
        {
            await _contexto.SaveChangesAsync(cancelamento);
            return true;
        }
        catch (DbUpdateException erro) when (EhChaveDuplicada(erro))
        {
            // O banco recusou a linha pela regra de NSU único (UQ_ProcTrans_Nsu): o NSU já existe.
            // A entidade sai do contexto para não ser enviada de novo em um próximo SaveChanges.
            _contexto.Entry(transacao).State = EntityState.Detached;
            return false;
        }
    }

    public async Task<List<TransacaoProcessada>> ListarAsync(
        string? codigoDoEstabelecimento, string? nsu, CancellationToken cancelamento)
    {
        // AsNoTracking: a listagem só lê. Os filtros entram na consulta apenas quando foram informados.
        IQueryable<TransacaoProcessada> consulta = _contexto.TransacoesProcessadas.AsNoTracking();

        if (codigoDoEstabelecimento is not null)
        {
            consulta = consulta.Where(t => t.CodigoDoEstabelecimento == codigoDoEstabelecimento);
        }

        if (nsu is not null)
        {
            consulta = consulta.Where(t => t.Nsu == nsu);
        }

        return await consulta.OrderBy(t => t.Id).ToListAsync(cancelamento);
    }

    private static bool EhChaveDuplicada(DbUpdateException erro)
    {
        // Erros de chave duplicada no SQL Server: 2627 quando a regra é uma constraint (PRIMARY KEY ou
        // UNIQUE) e 2601 quando é um índice único. Nesta tabela só pode ser o NSU: a outra chave é o Id,
        // que o próprio banco gera. Qualquer outro erro do banco continua subindo como exceção.
        return erro.InnerException is SqlException { Number: 2627 or 2601 };
    }
}
