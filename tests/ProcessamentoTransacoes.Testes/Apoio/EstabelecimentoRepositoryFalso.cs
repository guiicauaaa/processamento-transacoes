using ProcessamentoTransacoes.Api.Entidades;
using ProcessamentoTransacoes.Api.Repositories;

namespace ProcessamentoTransacoes.Testes.Apoio;

/// <summary>
/// Repositório de estabelecimentos na memória, para testar o Service sem banco.
/// Compara os textos sem diferenciar maiúsculas de minúsculas, como faz a collation padrão do SQL Server.
/// </summary>
public class EstabelecimentoRepositoryFalso : IEstabelecimentoRepository
{
    private readonly List<Estabelecimento> _estabelecimentos = new();
    private readonly List<TaxaDoEstabelecimento> _taxas = new();

    /// <summary>Os mesmos estabelecimentos e taxas do script <c>sql/02_seed.sql</c>.</summary>
    public static EstabelecimentoRepositoryFalso ComSeedDoEnunciado()
    {
        var repositorio = new EstabelecimentoRepositoryFalso();

        repositorio.AdicionarEstabelecimento("M001", taxaDeAntecipacao: 0.0150m);
        repositorio.AdicionarEstabelecimento("M002", taxaDeAntecipacao: 0.0200m);
        repositorio.AdicionarEstabelecimento("M003", taxaDeAntecipacao: 0.0100m);

        // M001 só tem taxa para crédito: débito sem taxa é o caso de teste do enunciado.
        repositorio.AdicionarTaxa("M001", "credito", "Visa", 0.0230m);
        repositorio.AdicionarTaxa("M001", "credito", "Mastercard", 0.0240m);
        repositorio.AdicionarTaxa("M001", "credito", "Elo", 0.0260m);
        repositorio.AdicionarTaxa("M002", "credito", "Visa", 0.0210m);
        repositorio.AdicionarTaxa("M002", "credito", "Mastercard", 0.0220m);
        repositorio.AdicionarTaxa("M002", "debito", "Visa", 0.0110m);
        repositorio.AdicionarTaxa("M002", "debito", "Mastercard", 0.0120m);
        repositorio.AdicionarTaxa("M003", "credito", "Visa", 0.0200m);
        repositorio.AdicionarTaxa("M003", "debito", "Visa", 0.0100m);
        repositorio.AdicionarTaxa("M003", "debito", "Elo", 0.0130m);

        return repositorio;
    }

    public void AdicionarEstabelecimento(string codigo, decimal taxaDeAntecipacao)
    {
        _estabelecimentos.Add(new Estabelecimento { Codigo = codigo, TaxaDeAntecipacao = taxaDeAntecipacao });
    }

    public void AdicionarTaxa(string codigoDoEstabelecimento, string formaDePagamento, string bandeira, decimal taxa)
    {
        _taxas.Add(new TaxaDoEstabelecimento
        {
            CodigoDoEstabelecimento = codigoDoEstabelecimento,
            FormaDePagamento = formaDePagamento,
            Bandeira = bandeira,
            Taxa = taxa,
        });
    }

    public Task<Estabelecimento?> ObterPorCodigoAsync(string codigo, CancellationToken cancelamento)
    {
        Estabelecimento? estabelecimento = _estabelecimentos.FirstOrDefault(e => Iguais(e.Codigo, codigo));

        return Task.FromResult(estabelecimento);
    }

    public Task<decimal?> ObterTaxaAsync(
        string codigoDoEstabelecimento, string formaDePagamento, string bandeira, CancellationToken cancelamento)
    {
        TaxaDoEstabelecimento? cadastrada = _taxas.FirstOrDefault(t =>
            Iguais(t.CodigoDoEstabelecimento, codigoDoEstabelecimento)
            && Iguais(t.FormaDePagamento, formaDePagamento)
            && Iguais(t.Bandeira, bandeira));

        // Nulo quando a combinação não tem taxa cadastrada, igual ao repositório de verdade.
        return Task.FromResult(cadastrada?.Taxa);
    }

    private static bool Iguais(string a, string b)
    {
        return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
    }
}
