// Registros, estornos e consultas de lançamentos a uma taxa constante. Usado com o Consolidado parado (CA-005)
// e depois durante a recuperação. Nenhuma falha é tolerada, e operação não iniciada também impede a meta.
import http from 'k6/http';
import exec from 'k6/execution';
import { Counter } from 'k6/metrics';
import { LANCAMENTOS, contagem, credencial, dia, estornar, numero, registrar, totalAnotado } from './comum.js';

const TAXA = Number(__ENV.TAXA || 10);
const SEGUNDOS = Number(__ENV.SEGUNDOS || 60);
const VUS = Number(__ENV.VUS || 200);

// Em cada dez iterações: oito registros, um registro seguido do seu estorno e uma consulta. São onze operações.
const comEstorno = (n) => n % 10 === 8;
const operacoesEm = (iteracoes) => iteracoes + Math.floor((iteracoes + 1) / 10);
const OFERECIDAS = operacoesEm(TAXA * SEGUNDOS);

const iteracoes = new Counter('iteracoes_iniciadas');
const iniciadas = new Counter('operacoes_iniciadas');
const certas = new Counter('operacoes_certas');
const falhas = new Counter('operacoes_com_falha');

export const options = {
  scenarios: {
    registro: {
      executor: 'constant-arrival-rate', rate: TAXA, timeUnit: '1s', duration: `${SEGUNDOS}s`,
      preAllocatedVUs: Math.min(20, VUS), maxVUs: VUS,
    },
  },
  thresholds: { operacoes_com_falha: ['count==0'], operacoes_certas: [`count>=${OFERECIDAS}`] },
};

export const setup = () => ({ credencial: credencial('carga-escrita'), execucao: Date.now().toString(36) });

export default function (dados) {
  iteracoes.add(1);
  const c = dados.credencial;
  const n = exec.scenario.iterationInTest;
  const chave = `${dados.execucao}-${n}`;
  if (n % 10 === 9) return operar(() => consultar(c, dia(-(n % 30))));
  const l = operar(() => registrar(c, chave,
    { tipo: n % 2 ? 'CREDITO' : 'DEBITO', valor: (100 + (n % 900)) / 100,
      dataEfetiva: dia(-(n % 30)), descricao: `Carga ${chave}` }));
  // Se o registro falhar, o estorno que dependia dele aparece como não iniciado.
  if (l && comEstorno(n)) operar(() => estornar(c, `${chave}-e`, l));
}

function operar(operacao) {
  iniciadas.add(1);
  const resultado = operacao();
  (resultado ? certas : falhas).add(1);
  return resultado;
}

function consultar(c, data) {
  const r = http.get(`${LANCAMENTOS}/v1/lancamentos?inicio=${data}&fim=${data}`, { headers: c.cabecalhos, timeout: '10s' });
  if (r.status !== 200) console.error(`Consulta de ${data}: ${r.status} ${r.error} ${r.body}`);
  return r.status === 200;
}

export function handleSummary(dados) {
  const [i, c, f] = ['operacoes_iniciadas', 'operacoes_certas', 'operacoes_com_falha'].map((n) => contagem(dados, n));
  // O k6 pode iniciar uma iteração a mais no limite do tempo. Ela também entra na conta.
  const oferecidas = Math.max(OFERECIDAS, operacoesEm(contagem(dados, 'iteracoes_iniciadas')));
  const tempo = dados.metrics.http_req_duration.values;
  return Object.assign(totalAnotado(dados), {
    stdout: `Lançamentos a ${TAXA} iterações/s por ${SEGUNDOS} s: ${oferecidas} operações oferecidas, ${c} certas, ${f} com falha, ` +
      `${oferecidas - i} não iniciadas, ${i - c - f} interrompidas. p95 ${numero(tempo['p(95)'], 1)} ms\n` +
      `  [${c === oferecidas ? 'atingida' : 'NÃO ATINGIDA'}] todas as operações oferecidas foram certas\n`,
  });
}
