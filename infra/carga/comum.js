import http from 'k6/http';
import exec from 'k6/execution';
import encoding from 'k6/encoding';
import { Counter } from 'k6/metrics';

export const LANCAMENTOS = 'http://lancamentos-api:8080';
export const CONSOLIDADO = 'http://consolidado-api:8080';
// Menor que a tolerância de encerramento do k6 (30 s): nenhuma escrita é cortada sem virar falha contada.
const ESPERA_DE_ESCRITA = '10s';

// Toda operação enviada termina em um destes dois contadores, inclusive as da preparação e as da sonda.
const confirmacoes = new Counter('confirmacoes');
const semConfirmacao = new Counter('sem_confirmacao');

/** Credencial real, emitida pelo Keycloak, e o comerciante que ela traz. */
export function credencial(cliente) {
  const r = http.post('http://identidade:8080/realms/cash-flow/protocol/openid-connect/token',
    { grant_type: 'client_credentials', client_id: cliente, client_secret: `segredo-local-${cliente}` },
    { tags: { name: 'credencial' } });
  if (r.status !== 200) exec.test.abort(`Sem credencial para ${cliente}: ${r.status}`);
  const token = r.json('access_token');
  const { comerciante_id: comerciante } = JSON.parse(encoding.b64decode(token.split('.')[1], 'rawurl', 's'));
  return { comerciante, cabecalhos: { Authorization: `Bearer ${token}` } };
}

/** Registra um lançamento. Devolve o lançamento confirmado, ou null se não houve confirmação. */
export function registrar(c, chave, { tipo, valor, dataEfetiva, descricao = null }) {
  const r = http.post(`${LANCAMENTOS}/v1/lancamentos`, JSON.stringify({ tipo, valor, dataEfetiva, descricao }), {
    headers: Object.assign({ 'Content-Type': 'application/json', 'Idempotency-Key': chave }, c.cabecalhos),
    timeout: ESPERA_DE_ESCRITA, tags: { name: 'POST lancamentos' },
  });
  return confirmar(c, chave, r, { tipo, valor, dataEfetiva, descricao, estornoDe: null });
}

/** Estorna um lançamento confirmado. O esperado é o tipo oposto, com o valor e a data do original. */
export function estornar(c, chave, original) {
  const r = http.post(`${LANCAMENTOS}/v1/lancamentos/${original.id}/estorno`, null, {
    headers: Object.assign({ 'Idempotency-Key': chave }, c.cabecalhos),
    timeout: ESPERA_DE_ESCRITA, tags: { name: 'POST estorno' },
  });
  return confirmar(c, chave, r, {
    tipo: original.tipo === 'CREDITO' ? 'DEBITO' : 'CREDITO',
    valor: original.valor, dataEfetiva: original.dataEfetiva, descricao: null, estornoDe: original.id,
  });
}

// Confirmação é um 201 que repete o que foi pedido. Cada uma é anotada com os dados ENVIADOS, mais o id e o horário
// recebidos. A conferência independente procura cada anotação no banco (infra/conferencia).
function confirmar(c, chave, r, pedido) {
  const l = r.status === 201 ? r.json() : null;
  if (!l || !l.id || !Object.keys(pedido).every((campo) => l[campo] === pedido[campo])) {
    semConfirmacao.add(1);
    console.error(`Sem confirmação válida para ${chave}: ${r.status} ${r.error} ${r.body}`);
    return null;
  }
  confirmacoes.add(1);
  console.log(['CONFIRMADA', c.comerciante, chave, l.id, pedido.tipo, pedido.valor.toFixed(2), pedido.dataEfetiva,
    pedido.descricao || '', pedido.estornoDe || '', l.registradoEm].join(','));
  return l;
}

/** Quantas confirmações a conferência deve encontrar anotadas. Sem isto, uma anotação perdida passaria despercebida. */
export const totalAnotado = (dados) => ({
  [`${__ENV.ARQUIVO}.total`]: `${contagem(dados, 'confirmacoes')} ${contagem(dados, 'sem_confirmacao')}\n`,
});

export const contagem = (dados, nome) => (dados.metrics[nome] ? dados.metrics[nome].values.count : 0);

/** Valores em centavos inteiros, para comparar sem ponto flutuante. */
export const centavos = (v) => Math.round(v * 100);

export function lerSaldo(resposta) {
  const j = resposta.json();
  return {
    anterior: centavos(j.saldoAnterior), creditos: centavos(j.totalCreditos), debitos: centavos(j.totalDebitos),
    resultado: centavos(j.resultadoDoDia), acumulado: centavos(j.saldoAcumulado),
  };
}

export const iguais = (a, b) => Object.keys(a).every((c) => a[c] === b[c]);
export const coerente = (s) => s.creditos - s.debitos === s.resultado && s.anterior + s.resultado === s.acumulado;

/** Dia de negócio em America/Sao_Paulo (UTC-3), com deslocamento em dias. */
export const dia = (deslocamento = 0) =>
  new Date(Date.now() - 3 * 3600e3 + deslocamento * 86400e3).toISOString().slice(0, 10);

export const numero = (v, casas = 0) => (v === undefined || v === null ? '-' : v.toFixed(casas));
