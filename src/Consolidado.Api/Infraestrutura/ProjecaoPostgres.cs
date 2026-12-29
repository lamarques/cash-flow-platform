using Consolidado.Api.Aplicacao;
using Consolidado.Api.Dominio;
using Npgsql;
using NpgsqlTypes;

namespace Consolidado.Api.Infraestrutura;

public sealed class ProjecaoPostgres(NpgsqlDataSource banco) : IProjecao
{
    public async Task<PosicaoDaProjecao> LerPosicao(CancellationToken cancelamento)
    {
        await using var comando = banco.CreateCommand("select geracao, posicao, ultimo_movimento from controle_projecao where id = 1");
        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        await leitor.ReadAsync(cancelamento);
        return new PosicaoDaProjecao(leitor.GetInt64(0), leitor.GetInt64(1), leitor.IsDBNull(2) ? null : leitor.GetGuid(2));
    }

    public async Task<ResultadoDoAvanco> Avancar(Avanco avanco, CancellationToken cancelamento)
    {
        await using var conexao = await banco.OpenConnectionAsync(cancelamento);
        await using var transacao = await conexao.BeginTransactionAsync(cancelamento);

        // A posição vem primeiro. A linha fica travada até a confirmação: outra instância, ou uma reconstrução, espera
        // aqui. Quando chega a vez dela, a condição deixa de valer.
        await using (var posicao = new NpgsqlCommand("""
            update controle_projecao set
              posicao = posicao + $3,
              ultimo_movimento = coalesce($4, ultimo_movimento),
              limite_observado = greatest(coalesce($5, limite_observado), posicao + $3),
              ultima_sincronizacao = greatest(ultima_sincronizacao, $6),
              estado = case when $7::text is null then 'NORMAL' else 'BLOQUEADA' end,
              codigo_bloqueio = $7,
              motivo_bloqueio = $8,
              bloqueada_desde = case when $7::text is not null then coalesce(bloqueada_desde, now()) end
            where id = 1 and geracao = $1 and posicao = $2
            """, conexao, transacao))
        {
            posicao.Parameters.AddWithValue(avanco.De.Geracao);
            posicao.Parameters.AddWithValue(avanco.De.Posicao);
            posicao.Parameters.AddWithValue((long)avanco.Movimentos.Count);
            posicao.Parameters.Add(Opcional(avanco.Movimentos.LastOrDefault()?.Id, NpgsqlDbType.Uuid));
            posicao.Parameters.Add(Opcional(avanco.LimiteObservado, NpgsqlDbType.Bigint));
            posicao.Parameters.Add(Opcional(avanco.Sincronizacao, NpgsqlDbType.TimestampTz));
            posicao.Parameters.Add(Opcional(avanco.Defeito?.Codigo, NpgsqlDbType.Text));
            posicao.Parameters.Add(Opcional(avanco.Defeito?.Motivo, NpgsqlDbType.Text));
            if (await posicao.ExecuteNonQueryAsync(cancelamento) == 0) return ResultadoDoAvanco.PosicaoMudou;
        }

        if (avanco.Movimentos.Count > 0)
        {
            var efeitos = EfeitoNoDia.Somar(avanco.Movimentos);
            // Em duas instruções porque o PostgreSQL confere a restrição de total não negativo na linha proposta para
            // inserção, antes de resolver o conflito. Uma redução seria recusada mesmo com saldo para ela.
            await using var totais = new NpgsqlBatch(conexao, transacao)
            {
                BatchCommands =
                {
                    ComEfeitos("""
                        insert into total_diario (comerciante_id, dia)
                        select * from unnest($1::text[], $2::date[]) on conflict do nothing
                        """, efeitos, comValores: false),
                    ComEfeitos("""
                        update total_diario t set creditos = t.creditos + e.creditos, debitos = t.debitos + e.debitos
                        from unnest($1::text[], $2::date[], $3::numeric[], $4::numeric[]) e (comerciante_id, dia, creditos, debitos)
                        where t.comerciante_id = e.comerciante_id and t.dia = e.dia
                        """, efeitos, comValores: true),
                },
            };
            try
            {
                await totais.ExecuteNonQueryAsync(cancelamento);
            }
            catch (PostgresException falha) when (falha.SqlState == PostgresErrorCodes.CheckViolation)
            {
                return ResultadoDoAvanco.TotalFicariaNegativo;
            }
        }

        await transacao.CommitAsync(cancelamento);
        return ResultadoDoAvanco.Gravado;
    }

    public async Task<ResultadoDaReconstrucao> Reconstruir(bool aceitarPerdaDaOrigem)
    {
        await using var conexao = await banco.OpenConnectionAsync();
        await using var transacao = await conexao.BeginTransactionAsync();
        await using (var limites = new NpgsqlCommand("set local lock_timeout = '30s'; set local statement_timeout = '5min'", conexao, transacao))
            await limites.ExecuteNonQueryAsync();

        // A mesma linha que todo avanço trava. Um avanço em curso termina antes. Os que já leram a posição perdem a
        // geração e não gravam depois.
        await using (var trava = new NpgsqlCommand("select codigo_bloqueio from controle_projecao where id = 1 for update", conexao, transacao))
            if (await trava.ExecuteScalarAsync() is Defeito.HistoricoDivergente && !aceitarPerdaDaOrigem)
                return ResultadoDaReconstrucao.RecusadaPorHistoricoDivergente;

        await using var recomeco = new NpgsqlCommand("""
            delete from total_diario;
            update controle_projecao set
              geracao = geracao + 1, posicao = 0, ultimo_movimento = null, limite_observado = 0,
              ultima_sincronizacao = null, estado = 'NORMAL', codigo_bloqueio = null, motivo_bloqueio = null, bloqueada_desde = null
            where id = 1
            """, conexao, transacao);
        await recomeco.ExecuteNonQueryAsync();
        await transacao.CommitAsync();
        return ResultadoDaReconstrucao.Iniciada;
    }

    public async Task<SaldoDiario?> LerSaldo(string comercianteId, DateOnly data, CancellationToken cancelamento)
    {
        // Uma só instrução: os totais e a data da sincronização pertencem à mesma visão dos dados.
        await using var comando = banco.CreateCommand("""
            select c.ultima_sincronizacao, t.anterior, t.creditos, t.debitos
            from controle_projecao c, lateral (
              select coalesce(sum(creditos - debitos) filter (where dia < $2), 0) anterior,
                     coalesce(sum(creditos) filter (where dia = $2), 0) creditos,
                     coalesce(sum(debitos) filter (where dia = $2), 0) debitos
              from total_diario where comerciante_id = $1 and dia <= $2
            ) t
            where c.id = 1
            """);
        comando.Parameters.AddWithValue(comercianteId);
        comando.Parameters.AddWithValue(data);
        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        await leitor.ReadAsync(cancelamento);
        return leitor.IsDBNull(0)
            ? null
            : new SaldoDiario(data, leitor.GetDecimal(1), leitor.GetDecimal(2), leitor.GetDecimal(3), leitor.GetDateTime(0));
    }

    public async Task<SituacaoDaConsolidacao> LerSituacao(CancellationToken cancelamento)
    {
        await using var comando = banco.CreateCommand("""
            select estado, posicao, limite_observado, ultima_sincronizacao,
                   greatest(0, extract(epoch from now() - ultima_sincronizacao))::float8,
                   codigo_bloqueio, motivo_bloqueio, bloqueada_desde
            from controle_projecao where id = 1
            """);
        await using var l = await comando.ExecuteReaderAsync(cancelamento);
        await l.ReadAsync(cancelamento);
        return new SituacaoDaConsolidacao(l.GetString(0), l.GetInt64(1), l.GetInt64(2),
            l.IsDBNull(3) ? null : l.GetDateTime(3), l.IsDBNull(3) ? null : Math.Round(l.GetDouble(4), 1),
            l.IsDBNull(5) ? null : new Bloqueio(l.GetInt64(1), l.GetString(5), l.GetString(6), l.GetDateTime(7)));
    }

    private static NpgsqlParameter Opcional(object? valor, NpgsqlDbType tipo) =>
        new() { Value = valor ?? DBNull.Value, NpgsqlDbType = tipo };

    private static NpgsqlBatchCommand ComEfeitos(string sql, IReadOnlyList<EfeitoNoDia> efeitos, bool comValores)
    {
        var comando = new NpgsqlBatchCommand(sql);
        comando.Parameters.AddWithValue(efeitos.Select(e => e.ComercianteId).ToArray());
        comando.Parameters.AddWithValue(efeitos.Select(e => e.Dia).ToArray());
        if (!comValores) return comando;
        comando.Parameters.AddWithValue(efeitos.Select(e => e.Creditos).ToArray());
        comando.Parameters.AddWithValue(efeitos.Select(e => e.Debitos).ToArray());
        return comando;
    }
}
