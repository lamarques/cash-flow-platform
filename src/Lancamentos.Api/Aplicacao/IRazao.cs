using Lancamentos.Api.Dominio;

namespace Lancamentos.Api.Aplicacao;

/// <summary>Identifica uma operação do comerciante e o conteúdo com que ela foi pedida.</summary>
public sealed record Operacao(string ComercianteId, string Chave, byte[] Impressao);

public enum ResultadoDaGravacao { Gravado, ChaveOuEstornoJaExiste }

/// <summary>O razão visto pelos casos de uso do comerciante. Todo acesso leva a referência do comerciante.</summary>
public interface IRazao
{
    Task<(Lancamento Lancamento, byte[] Impressao)?> BuscarPorChave(string comercianteId, string chave);
    Task<LancamentoNoHistorico?> Buscar(string comercianteId, Guid id);

    /// <summary>Numera e insere em uma única instrução, a última antes da confirmação (ADR-0003).</summary>
    Task<(ResultadoDaGravacao Resultado, Lancamento? Lancamento)> Gravar(NovoLancamento novo, Operacao operacao);

    Task<IReadOnlyList<LancamentoNoHistorico>> Listar(
        string comercianteId, DateOnly inicio, DateOnly fim, int limite, Guid? depoisDe, CancellationToken cancelamento);
}

/// <summary>O razão visto pela integração, sem separação por comerciante.</summary>
public interface ILeituraDeMovimentos
{
    Task<PaginaDeMovimentos> Ler(long depoisDe, int limite, CancellationToken cancelamento);
}

public sealed record MovimentoNumerado(long Sequencia, Lancamento Lancamento);

/// <param name="IdAnterior">Id do lançamento na posição pedida. Nulo se ela não existir neste razão.</param>
/// <param name="LimiteSeguro">Maior sequência confirmada, na mesma visão dos dados que os movimentos.</param>
public sealed record PaginaDeMovimentos(
    Guid? IdAnterior, long LimiteSeguro, DateTime LidoEm, IReadOnlyList<MovimentoNumerado> Movimentos);
