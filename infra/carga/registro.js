// Registros, estornos e consultas de lançamentos a uma taxa constante. Usado com o Consolidado parado (CA-005)
// e depois durante a recuperação. Nenhuma falha é tolerada.
import http from 'k6/http';
import exec from 'k6/execution';
import { Counter } from 'k6/metrics';
import { LANCAMENTOS, credencial, dia, estornar, numero, registrar } from './comum.js';

const TAXA = Number(__ENV.TAXA || 10);
const SEGUNDOS = Number(__ENV.SEGUNDOS || 60);
const certas = new Counter('operacoes_certas');
const falhas = new Counter('operacoes_com_falha');

export const options = {
  scenarios: {
    registro: {
      executor: 'constant-arrival-rate', rate: TAXA, timeUnit: '1s', duration: `${SEGUNDOS}s`,
      preAllocatedVUs: 20, maxVUs: 200,
    },
  },
  thresholds: { operacoes_com_falha: ['count==0'], operacoes_certas: [`count>=${TAXA * SEGUNDOS}`] },
};

export const setup = () => ({ credencial: credencial('carga-escrita'), execucao: Date.now().toString(36) });

// Uma operação por iteração. Em cada dez: oito registros, um registro com estorno e uma consulta.
export default function (c) {
  const n = exec.scenario.iterationInTest;
  const chave = `${c.execucao}-${n}`;
  if (n % 10 === 9) {
    const data = dia(-(n % 30));
    return contar(http.get(`${LANCAMENTOS}/v1/lancamentos?inicio=${data}&fim=${data}`, { headers: c.credencial }), 200);
  }
  const r = registrar(c.credencial, chave, { tipo: n % 2 ? 'CREDITO' : 'DEBITO', valor: (100 + (n % 900)) / 100, dataEfetiva: dia(-(n % 30)) });
  contar(r, 201);
  if (n % 10 === 8 && r.status === 201) contar(estornar(c.credencial, `${chave}-e`, r.json('id')), 201);
}

function contar(r, esperado) {
  if (r.status === esperado) return certas.add(1);
  falhas.add(1);
  console.error(`${r.request.method} ${r.request.url}: ${r.status} ${r.body}`);
}

export function handleSummary(dados) {
  const total = (nome) => (dados.metrics[nome] ? dados.metrics[nome].values.count : 0);
  return {
    stdout: `Lançamentos a ${TAXA}/s por ${SEGUNDOS} s: ${total('operacoes_certas')} operações certas, ` +
      `${total('operacoes_com_falha')} com falha, p95 ${numero(dados.metrics.http_req_duration.values['p(95)'], 1)} ms\n`,
  };
}
