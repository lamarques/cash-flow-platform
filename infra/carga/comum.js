import http from 'k6/http';
import exec from 'k6/execution';

export const LANCAMENTOS = 'http://lancamentos-api:8080';
export const CONSOLIDADO = 'http://consolidado-api:8080';

/** Credencial real, emitida pelo Keycloak. */
export function credencial(cliente) {
  const r = http.post('http://identidade:8080/realms/cash-flow/protocol/openid-connect/token',
    { grant_type: 'client_credentials', client_id: cliente, client_secret: `segredo-local-${cliente}` },
    { tags: { name: 'credencial' } });
  if (r.status !== 200) exec.test.abort(`Sem credencial para ${cliente}: ${r.status}`);
  return { Authorization: `Bearer ${r.json('access_token')}` };
}

export function registrar(cabecalhos, chave, corpo) {
  return http.post(`${LANCAMENTOS}/v1/lancamentos`, JSON.stringify(corpo), {
    headers: Object.assign({ 'Content-Type': 'application/json', 'Idempotency-Key': chave }, cabecalhos),
    tags: { name: 'POST lancamentos' },
  });
}

export function estornar(cabecalhos, chave, id) {
  return http.post(`${LANCAMENTOS}/v1/lancamentos/${id}/estorno`, null, {
    headers: Object.assign({ 'Idempotency-Key': chave }, cabecalhos),
    tags: { name: 'POST estorno' },
  });
}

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
