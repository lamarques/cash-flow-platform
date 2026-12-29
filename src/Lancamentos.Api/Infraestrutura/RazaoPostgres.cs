using Lancamentos.Api.Aplicacao;
using Lancamentos.Api.Dominio;
using Npgsql;
using NpgsqlTypes;

namespace Lancamentos.Api.Infraestrutura;

public sealed class RazaoPostgres(NpgsqlDataSource banco) : IRazao, ILeituraDeMovimentos
{
    private const string Colunas =
        "l.id, l.comerciante_id, l.tipo, l.valor, l.data_efetiva, l.registrado_em, l.descricao, l.estorno_de";

    public async Task<(Lancamento Lancamento, byte[] Impressao)?> BuscarPorChave(string comercianteId, string chave)
    {
        await using var comando = banco.CreateCommand(
            $"select {Colunas}, l.impressao_pedido from lancamento l where l.comerciante_id = $1 and l.chave_operacao = $2");
        comando.Parameters.AddWithValue(comercianteId);
        comando.Parameters.AddWithValue(chave);
        await using var leitor = await comando.ExecuteReaderAsync();
        return await leitor.ReadAsync() ? (LerLancamento(leitor), leitor.GetFieldValue<byte[]>(8)) : null;
    }

    public async Task<LancamentoNoHistorico?> Buscar(string comercianteId, Guid id)
    {
        await using var comando = banco.CreateCommand($"""
            select {Colunas}, e.id
            from lancamento l left join lancamento e on e.estorno_de = l.id
            where l.comerciante_id = $1 and l.id = $2
            """);
        comando.Parameters.AddWithValue(comercianteId);
        comando.Parameters.AddWithValue(id);
        await using var leitor = await comando.ExecuteReaderAsync();
        return await leitor.ReadAsync() ? LerDoHistorico(leitor) : null;
    }

    public async Task<(ResultadoDaGravacao, Lancamento?)> Gravar(NovoLancamento novo, Operacao operacao)
    {
        // Uma instrução é uma transação. A trava do contador dura desta instrução até a confirmação, sem ida e volta
        // pela rede no meio. Se a inserção falhar, o contador volta junto: não há lacunas.
        await using var comando = banco.CreateCommand("""
            with s as (
              update controle_sequencia set ultima = ultima + 1 where id = 1 returning ultima
            )
            insert into lancamento (id, sequencia, comerciante_id, tipo, valor, data_efetiva, registrado_em,
                                    descricao, estorno_de, chave_operacao, impressao_pedido)
            select $1, s.ultima, $2, $3, $4, $5, clock_timestamp(), $6, $7, $8, $9 from s
            returning registrado_em
            """);
        comando.Parameters.AddWithValue(novo.Id);
        comando.Parameters.AddWithValue(novo.ComercianteId);
        comando.Parameters.AddWithValue(novo.Tipo.ToString());
        comando.Parameters.AddWithValue(novo.Valor);
        comando.Parameters.AddWithValue(novo.DataEfetiva);
        comando.Parameters.Add(new() { Value = (object?)novo.Descricao ?? DBNull.Value, NpgsqlDbType = NpgsqlDbType.Text });
        comando.Parameters.Add(new() { Value = (object?)novo.EstornoDe ?? DBNull.Value, NpgsqlDbType = NpgsqlDbType.Uuid });
        comando.Parameters.AddWithValue(operacao.Chave);
        comando.Parameters.AddWithValue(operacao.Impressao);
        try
        {
            var registradoEm = (DateTime)(await comando.ExecuteScalarAsync())!;
            return (ResultadoDaGravacao.Gravado, new Lancamento(novo.Id, novo.ComercianteId, novo.Tipo, novo.Valor,
                novo.DataEfetiva, registradoEm, novo.Descricao, novo.EstornoDe));
        }
        catch (PostgresException falha) when (falha.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            return (ResultadoDaGravacao.ChaveOuEstornoJaExiste, null);
        }
    }

    public async Task<IReadOnlyList<LancamentoNoHistorico>> Listar(
        string comercianteId, DateOnly inicio, DateOnly fim, int limite, Guid? depoisDe, CancellationToken cancelamento)
    {
        // A continuação usa a posição do último item, e não um deslocamento: registros novos não repetem nem
        // escondem itens já ordenados.
        await using var comando = banco.CreateCommand($"""
            select {Colunas}, e.id
            from lancamento l left join lancamento e on e.estorno_de = l.id
            where l.comerciante_id = $1 and l.data_efetiva between $2 and $3
              and ($5::uuid is null or (l.data_efetiva, l.sequencia) >
                   (select c.data_efetiva, c.sequencia from lancamento c where c.id = $5 and c.comerciante_id = $1))
            order by l.data_efetiva, l.sequencia
            limit $4
            """);
        comando.Parameters.AddWithValue(comercianteId);
        comando.Parameters.AddWithValue(inicio);
        comando.Parameters.AddWithValue(fim);
        comando.Parameters.AddWithValue(limite);
        comando.Parameters.Add(new() { Value = (object?)depoisDe ?? DBNull.Value, NpgsqlDbType = NpgsqlDbType.Uuid });
        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        var itens = new List<LancamentoNoHistorico>();
        while (await leitor.ReadAsync(cancelamento)) itens.Add(LerDoHistorico(leitor));
        return itens;
    }

    public async Task<PaginaDeMovimentos> Ler(long depoisDe, int limite, CancellationToken cancelamento)
    {
        // Uma só instrução: limite, âncora e movimentos vêm da mesma visão dos dados. Em duas, o limite poderia
        // citar um movimento que a página não trouxe.
        await using var comando = banco.CreateCommand($"""
            select s.ultima, statement_timestamp(), (select a.id from lancamento a where a.sequencia = $1),
                   l.sequencia, {Colunas}
            from controle_sequencia s
            left join lateral (
              select * from lancamento m where m.sequencia > $1 order by m.sequencia limit $2
            ) l on true
            where s.id = 1
            order by l.sequencia
            """);
        comando.Parameters.AddWithValue(depoisDe);
        comando.Parameters.AddWithValue(limite);
        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        await leitor.ReadAsync(cancelamento);
        var limiteSeguro = leitor.GetInt64(0);
        var lidoEm = leitor.GetDateTime(1);
        Guid? idAnterior = leitor.IsDBNull(2) ? null : leitor.GetGuid(2);
        var movimentos = new List<MovimentoNumerado>();
        if (!leitor.IsDBNull(3))
            do movimentos.Add(new MovimentoNumerado(leitor.GetInt64(3), LerLancamento(leitor, 4)));
            while (await leitor.ReadAsync(cancelamento));
        return new PaginaDeMovimentos(idAnterior, limiteSeguro, lidoEm, movimentos);
    }

    private static LancamentoNoHistorico LerDoHistorico(NpgsqlDataReader l) =>
        new(LerLancamento(l), l.IsDBNull(8) ? null : l.GetGuid(8));

    private static Lancamento LerLancamento(NpgsqlDataReader l, int i = 0) => new(
        l.GetGuid(i), l.GetString(i + 1), Enum.Parse<TipoLancamento>(l.GetString(i + 2)), l.GetDecimal(i + 3),
        l.GetFieldValue<DateOnly>(i + 4), l.GetDateTime(i + 5),
        l.IsDBNull(i + 6) ? null : l.GetString(i + 6), l.IsDBNull(i + 7) ? null : l.GetGuid(i + 7));
}
