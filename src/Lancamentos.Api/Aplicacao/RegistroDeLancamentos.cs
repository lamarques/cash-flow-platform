using Lancamentos.Api.Dominio;
using Plataforma.Web;

namespace Lancamentos.Api.Aplicacao;

/// <param name="Repetido">Verdadeiro se a resposta é a da operação original, reconhecida em um reenvio.</param>
public sealed record ResultadoDoRegistro(Lancamento? Lancamento, bool Repetido, Recusa? Recusa)
{
    public static ResultadoDoRegistro Recusado(Recusa recusa) => new(null, false, recusa);
}

/// <summary>
/// Registro (RF-001) e estorno (RF-005). Os dois seguem a mesma ordem: reconhecer o reenvio, aplicar as regras e
/// gravar. Tudo o que pode ser verificado antes acontece antes, para encurtar a trava da sequência.
/// </summary>
public sealed class RegistroDeLancamentos(IRazao razao, DataDeNegocio data, ILogger<RegistroDeLancamentos> log)
{
    public Task<ResultadoDoRegistro> Registrar(string comercianteId, string chave, PedidoDeLancamento pedido) =>
        Executar(new Operacao(comercianteId, chave, ImpressaoDoPedido.DeLancamento(pedido)),
            () => Task.FromResult(pedido.Validar(comercianteId, data.Hoje())));

    public Task<ResultadoDoRegistro> Estornar(string comercianteId, string chave, Guid original) =>
        Executar(new Operacao(comercianteId, chave, ImpressaoDoPedido.DeEstorno(original)),
            async () => await razao.Buscar(comercianteId, original) switch
            {
                null => (null, Recusas.NaoEncontrado),
                { Lancamento.EhEstorno: true } => (null, Recusas.EstornoNaoPodeSerEstornado),
                { EstornadoPor: not null } => (null, Recusas.JaEstornado),
                { Lancamento: var lancamento } => (NovoLancamento.EstornoDoLancamento(lancamento), null),
            });

    private async Task<ResultadoDoRegistro> Executar(
        Operacao operacao, Func<Task<(NovoLancamento? Novo, Recusa? Recusa)>> preparar)
    {
        if (await Reconhecer(operacao) is { } jaExiste) return jaExiste;

        var (novo, recusa) = await preparar();
        // Um reenvio simultâneo pode ter sido confirmado depois da primeira verificação. Sem olhar de novo, o reenvio
        // de um estorno receberia "já estornado" em vez da resposta original.
        if (recusa is not null) return await Reconhecer(operacao) ?? ResultadoDoRegistro.Recusado(recusa);

        var (resultado, gravado) = await razao.Gravar(novo!, operacao);
        if (resultado == ResultadoDaGravacao.Gravado)
        {
            log.LogInformation("Lançamento {Id} confirmado. Estorno: {EhEstorno}", gravado!.Id, gravado.EhEstorno);
            return new ResultadoDoRegistro(gravado, Repetido: false, null);
        }

        // Outro pedido foi confirmado entre a verificação e a gravação. Se tem a mesma chave, é a mesma operação.
        // Se não tem, a unicidade violada foi a do estorno.
        return await Reconhecer(operacao) ?? ResultadoDoRegistro.Recusado(Recusas.JaEstornado);
    }

    private async Task<ResultadoDoRegistro?> Reconhecer(Operacao operacao)
    {
        if (await razao.BuscarPorChave(operacao.ComercianteId, operacao.Chave) is not var (lancamento, impressao))
            return null;
        return impressao.AsSpan().SequenceEqual(operacao.Impressao)
            ? new ResultadoDoRegistro(lancamento, Repetido: true, null)
            : ResultadoDoRegistro.Recusado(Recusas.ConflitoDeOperacao);
    }
}
